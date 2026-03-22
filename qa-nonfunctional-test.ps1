$ErrorActionPreference = "Stop"

$backendDir = "D:\Personal Finance Tracker\backend"
$stdoutLog = Join-Path $backendDir "qa_nonfunc_stdout.log"
$stderrLog = Join-Path $backendDir "qa_nonfunc_stderr.log"

function Start-Backend {
    $script:BackendProc = Start-Process -FilePath "dotnet" -ArgumentList "run --urls http://localhost:5278" -WorkingDirectory $backendDir -PassThru -RedirectStandardOutput $stdoutLog -RedirectStandardError $stderrLog
    $ready = $false
    for ($i = 0; $i -lt 40; $i++) {
        Start-Sleep -Milliseconds 500
        try {
            $openapi = Invoke-WebRequest -Uri "http://localhost:5278/openapi/v1.json" -Method GET -SkipHttpErrorCheck
            if ([int]$openapi.StatusCode -eq 200) {
                $ready = $true
                break
            }
        }
        catch {
            # wait
        }

        if ($script:BackendProc.HasExited) {
            break
        }
    }

    if (-not $ready) {
        throw "Backend failed to start."
    }
}

function Stop-Backend {
    if ($script:BackendProc -and -not $script:BackendProc.HasExited) {
        Stop-Process -Id $script:BackendProc.Id -Force
    }
}

function Invoke-Api {
    param(
        [string]$Method,
        [string]$Path,
        $Body = $null,
        [string]$Token = ""
    )

    $uri = "http://localhost:5278/api$Path"
    $headers = @{}
    if ($Token) {
        $headers["Authorization"] = "Bearer $Token"
    }

    if ($null -ne $Body) {
        $json = $Body | ConvertTo-Json -Depth 20
        $response = Invoke-WebRequest -Uri $uri -Method $Method -Headers $headers -ContentType "application/json" -Body $json -SkipHttpErrorCheck
    }
    else {
        $response = Invoke-WebRequest -Uri $uri -Method $Method -Headers $headers -SkipHttpErrorCheck
    }

    $parsed = $null
    if ($response.Content) {
        try {
            $parsed = $response.Content | ConvertFrom-Json -Depth 20
        }
        catch {
            $parsed = $null
        }
    }

    [pscustomobject]@{
        Status  = [int]$response.StatusCode
        Json    = $parsed
        Raw     = $response.Content
        Headers = $response.Headers
    }
}

function Get-P95 {
    param([double[]]$Values)
    if ($Values.Count -eq 0) { return 0 }
    $sorted = $Values | Sort-Object
    $index = [Math]::Ceiling(0.95 * $sorted.Count) - 1
    if ($index -lt 0) { $index = 0 }
    [Math]::Round($sorted[$index], 2)
}

function Measure-Sequential {
    param(
        [string]$Path,
        [int]$Iterations,
        [string]$Token
    )
    $times = New-Object System.Collections.Generic.List[double]
    $success = 0
    $failed = 0
    for ($i = 0; $i -lt $Iterations; $i++) {
        $sw = [System.Diagnostics.Stopwatch]::StartNew()
        try {
            $resp = Invoke-WebRequest -Uri ("http://localhost:5278/api" + $Path) -Headers @{ Authorization = "Bearer $Token" } -SkipHttpErrorCheck
            if ([int]$resp.StatusCode -eq 200) {
                $success++
            }
            else {
                $failed++
            }
        }
        catch {
            $failed++
        }
        $sw.Stop()
        $times.Add($sw.Elapsed.TotalMilliseconds)
    }

    [pscustomobject]@{
        Iterations = $Iterations
        Success    = $success
        Failed     = $failed
        AvgMs      = [Math]::Round(($times | Measure-Object -Average).Average, 2)
        MinMs      = [Math]::Round(($times | Measure-Object -Minimum).Minimum, 2)
        MaxMs      = [Math]::Round(($times | Measure-Object -Maximum).Maximum, 2)
        P95Ms      = Get-P95 -Values $times.ToArray()
    }
}

function Measure-Concurrent {
    param(
        [string]$Path,
        [int]$Requests,
        [int]$Throttle,
        [string]$Token
    )

    $runs = 1..$Requests | ForEach-Object -Parallel {
        $sw = [System.Diagnostics.Stopwatch]::StartNew()
        $status = 0
        try {
            $resp = Invoke-WebRequest -Uri ("http://localhost:5278/api" + $using:Path) -Headers @{ Authorization = "Bearer $using:Token" } -SkipHttpErrorCheck
            $status = [int]$resp.StatusCode
        }
        catch {
            $status = 0
        }
        $sw.Stop()
        [pscustomobject]@{
            Status = $status
            Ms     = $sw.Elapsed.TotalMilliseconds
        }
    } -ThrottleLimit $Throttle

    $times = @($runs | ForEach-Object { [double]$_.Ms })
    $success = @($runs | Where-Object { $_.Status -eq 200 }).Count
    $failed = $Requests - $success

    [pscustomobject]@{
        Requests    = $Requests
        Throttle    = $Throttle
        Success     = $success
        Failed      = $failed
        SuccessRate = [Math]::Round(($success / $Requests) * 100, 2)
        AvgMs       = [Math]::Round(($times | Measure-Object -Average).Average, 2)
        MinMs       = [Math]::Round(($times | Measure-Object -Minimum).Minimum, 2)
        MaxMs       = [Math]::Round(($times | Measure-Object -Maximum).Maximum, 2)
        P95Ms       = Get-P95 -Values $times
    }
}

try {
    Start-Backend

    # Setup data
    $email1 = "nf1_$([DateTime]::UtcNow.ToString('yyyyMMddHHmmssfff'))@example.com"
    $password = "Passw0rdA"
    $reg1 = Invoke-Api -Method POST -Path "/auth/register" -Body @{
        email       = $email1
        password    = $password
        displayName = "NF User 1"
    }
    $token1 = $reg1.Json.accessToken

    $account1 = Invoke-Api -Method POST -Path "/accounts" -Token $token1 -Body @{
        name           = "NF Checking"
        type           = "BankAccount"
        openingBalance = 10000
        institutionName = "NF Bank"
    }
    $account1Id = $account1.Json.id

    $categories = Invoke-Api -Method GET -Path "/categories" -Token $token1
    $expenseCategoryId = ($categories.Json | Where-Object { $_.type -eq "Expense" } | Select-Object -First 1).id
    $incomeCategoryId = ($categories.Json | Where-Object { $_.type -eq "Income" } | Select-Object -First 1).id

    for ($i = 0; $i -lt 30; $i++) {
        $kind = if ($i % 5 -eq 0) { "Income" } else { "Expense" }
        $categoryId = if ($kind -eq "Income") { $incomeCategoryId } else { $expenseCategoryId }
        $amount = if ($kind -eq "Income") { 500 } else { 50 + ($i % 10) }
        Invoke-Api -Method POST -Path "/transactions" -Token $token1 -Body @{
            type      = $kind
            amount    = $amount
            date      = [DateTime]::UtcNow.ToString("yyyy-MM-dd")
            accountId = $account1Id
            categoryId = $categoryId
            merchant  = "NF Merchant $i"
            note      = "NF note $i"
            tags      = @("nf", "seed")
        } | Out-Null
    }

    # Performance
    $perf = [ordered]@{
        DashboardSequential   = Measure-Sequential -Path "/dashboard/summary" -Iterations 120 -Token $token1
        TransactionsSequential = Measure-Sequential -Path "/transactions?page=1&pageSize=30" -Iterations 120 -Token $token1
        DashboardConcurrent   = Measure-Concurrent -Path "/dashboard/summary" -Requests 240 -Throttle 30 -Token $token1
    }

    # Security
    $security = [ordered]@{}

    $unauth = Invoke-Api -Method GET -Path "/accounts"
    $security.UnauthorizedProtectedEndpoint = [pscustomobject]@{
        Status = $unauth.Status
        Passed = ($unauth.Status -eq 401)
    }

    $invalidTokenResp = Invoke-Api -Method GET -Path "/accounts" -Token "this.is.not.valid"
    $security.InvalidTokenRejected = [pscustomobject]@{
        Status = $invalidTokenResp.Status
        Passed = ($invalidTokenResp.Status -eq 401)
    }

    $tamperedToken = $token1.Substring(0, $token1.Length - 2) + "zz"
    $tamperedResp = Invoke-Api -Method GET -Path "/accounts" -Token $tamperedToken
    $security.TamperedTokenRejected = [pscustomobject]@{
        Status = $tamperedResp.Status
        Passed = ($tamperedResp.Status -eq 401)
    }

    $email2 = "nf2_$([DateTime]::UtcNow.ToString('yyyyMMddHHmmssfff'))@example.com"
    $reg2 = Invoke-Api -Method POST -Path "/auth/register" -Body @{
        email       = $email2
        password    = $password
        displayName = "NF User 2"
    }
    $token2 = $reg2.Json.accessToken

    $idor = Invoke-Api -Method PUT -Path "/accounts/$account1Id" -Token $token2 -Body @{
        name           = "IDOR attempt"
        type           = "BankAccount"
        openingBalance = 1
        institutionName = "X"
    }
    $security.CrossUserIdorBlocked = [pscustomobject]@{
        Status = $idor.Status
        Passed = ($idor.Status -eq 404 -or $idor.Status -eq 403)
    }

    $sqli = Invoke-Api -Method GET -Path "/transactions?search=' OR 1=1 --" -Token $token1
    $security.SqlInjectionStringHandling = [pscustomobject]@{
        Status = $sqli.Status
        Passed = ($sqli.Status -eq 200)
    }

    $badLoginStatuses = @()
    for ($i = 0; $i -lt 12; $i++) {
        $badLogin = Invoke-Api -Method POST -Path "/auth/login" -Body @{
            email    = $email1
            password = "WrongPass123"
        }
        $badLoginStatuses += $badLogin.Status
    }
    $security.LoginRateLimiting = [pscustomobject]@{
        Statuses = $badLoginStatuses
        Has429   = ($badLoginStatuses -contains 429)
    }

    $corsHeaders = @{
        Origin = "http://evil.example.com"
        "Access-Control-Request-Method" = "GET"
    }
    $corsResp = Invoke-WebRequest -Uri "http://localhost:5278/api/accounts" -Method OPTIONS -Headers $corsHeaders -SkipHttpErrorCheck
    $allowOrigin = $corsResp.Headers["Access-Control-Allow-Origin"]
    $security.CorsPolicy = [pscustomobject]@{
        Status                     = [int]$corsResp.StatusCode
        AccessControlAllowOrigin   = $allowOrigin
        RejectsUnknownOriginByCors = [string]::IsNullOrWhiteSpace($allowOrigin)
    }

    $openapiResp = Invoke-WebRequest -Uri "http://localhost:5278/openapi/v1.json" -SkipHttpErrorCheck
    $securityHeaders = @(
        "Strict-Transport-Security",
        "X-Content-Type-Options",
        "X-Frame-Options",
        "Content-Security-Policy"
    )
    $missingHeaders = @()
    foreach ($header in $securityHeaders) {
        if (-not $openapiResp.Headers[$header]) {
            $missingHeaders += $header
        }
    }
    $security.SecurityHeaders = [pscustomobject]@{
        MissingHeaders = $missingHeaders
        CountMissing   = $missingHeaders.Count
    }

    # Accessibility/usability static heuristics
    $frontendSrc = "D:\Personal Finance Tracker\frontend\src"
    $tsxFiles = Get-ChildItem -Path $frontendSrc -Recurse -File -Include *.tsx
    $inputsNoAria = @()
    $selectsNoAria = @()
    foreach ($file in $tsxFiles) {
        $lineNum = 0
        foreach ($line in Get-Content $file.FullName) {
            $lineNum++
            if ($line -match "<input" -and $line -notmatch "aria-label" -and $line -notmatch 'type="hidden"') {
                $inputsNoAria += "$($file.Name):$lineNum"
            }
            if ($line -match "<select" -and $line -notmatch "aria-label") {
                $selectsNoAria += "$($file.Name):$lineNum"
            }
        }
    }
    $a11yStatic = [ordered]@{
        InputsWithoutAriaLabelCount  = $inputsNoAria.Count
        SelectsWithoutAriaLabelCount = $selectsNoAria.Count
        SelectsWithoutAriaLabelSample = ($selectsNoAria | Select-Object -First 10)
    }

    # Compatibility signals
    $styleFile = "D:\Personal Finance Tracker\frontend\src\style.css"
    $styleContent = Get-Content $styleFile -Raw
    $compatibility = [ordered]@{
        HasResponsiveMediaQuery = ($styleContent -match "@media\s*\(max-width")
        UsesBackdropFilter      = ($styleContent -match "backdrop-filter")
        UsesDvhUnits            = ($styleContent -match "dvh")
    }

    [pscustomobject]@{
        Timestamp      = [DateTime]::UtcNow.ToString("o")
        Performance    = $perf
        Security       = $security
        Accessibility  = $a11yStatic
        Compatibility  = $compatibility
    } | ConvertTo-Json -Depth 20
}
finally {
    Stop-Backend
}
