$ErrorActionPreference = "Stop"

$backendDir = "D:\Personal Finance Tracker\backend"
$stdoutLog = Join-Path $backendDir "qa_perf_stdout.log"
$stderrLog = Join-Path $backendDir "qa_perf_stderr.log"

$proc = Start-Process -FilePath "dotnet" -ArgumentList "run --urls http://localhost:5278" -WorkingDirectory $backendDir -PassThru -RedirectStandardOutput $stdoutLog -RedirectStandardError $stderrLog

try {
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
    }

    if (-not $ready) {
        throw "API not ready"
    }

    $email = "perf_$([DateTime]::UtcNow.ToString('yyyyMMddHHmmssfff'))@example.com"
    $registerBody = @{
        email       = $email
        password    = "Passw0rdA"
        displayName = "Perf User"
    } | ConvertTo-Json
    $registerResponse = Invoke-WebRequest -Uri "http://localhost:5278/api/auth/register" -Method POST -ContentType "application/json" -Body $registerBody -SkipHttpErrorCheck
    $token = ($registerResponse.Content | ConvertFrom-Json).accessToken
    $headers = @{ Authorization = "Bearer $token" }

    $accountBody = @{
        name           = "Perf Account"
        type           = "BankAccount"
        openingBalance = 1000
        institutionName = "Perf"
    } | ConvertTo-Json
    $accountResponse = Invoke-WebRequest -Uri "http://localhost:5278/api/accounts" -Method POST -Headers $headers -ContentType "application/json" -Body $accountBody -SkipHttpErrorCheck
    $accountId = ($accountResponse.Content | ConvertFrom-Json).id

    $categories = Invoke-WebRequest -Uri "http://localhost:5278/api/categories" -Headers $headers -SkipHttpErrorCheck
    $expenseCategoryId = (($categories.Content | ConvertFrom-Json) | Where-Object { $_.type -eq "Expense" } | Select-Object -First 1).id

    $transactionBody = @{
        type      = "Expense"
        amount    = 25
        date      = [DateTime]::UtcNow.ToString("yyyy-MM-dd")
        accountId = $accountId
        categoryId = $expenseCategoryId
        merchant  = "Perf"
        note      = "Perf request"
        tags      = @("perf")
    } | ConvertTo-Json
    Invoke-WebRequest -Uri "http://localhost:5278/api/transactions" -Method POST -Headers $headers -ContentType "application/json" -Body $transactionBody -SkipHttpErrorCheck | Out-Null

    $samples = @()
    for ($j = 0; $j -lt 10; $j++) {
        $sw = [System.Diagnostics.Stopwatch]::StartNew()
        $dashboard = Invoke-WebRequest -Uri "http://localhost:5278/api/dashboard/summary" -Headers $headers -SkipHttpErrorCheck
        $sw.Stop()
        if ([int]$dashboard.StatusCode -ne 200) {
            throw "Dashboard request failed with status $([int]$dashboard.StatusCode)"
        }
        $samples += $sw.Elapsed.TotalMilliseconds
    }

    $avg = [Math]::Round(($samples | Measure-Object -Average).Average, 2)
    $max = [Math]::Round(($samples | Measure-Object -Maximum).Maximum, 2)
    $min = [Math]::Round(($samples | Measure-Object -Minimum).Minimum, 2)
    [pscustomobject]@{
        AverageMs = $avg
        MinMs     = $min
        MaxMs     = $max
        Samples   = $samples.Count
    } | ConvertTo-Json -Depth 5
}
finally {
    if ($proc -and -not $proc.HasExited) {
        Stop-Process -Id $proc.Id -Force
    }
}
