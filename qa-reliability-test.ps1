$ErrorActionPreference = "Stop"

$backendDir = "D:\Personal Finance Tracker\backend"
$stdoutLog = Join-Path $backendDir "qa_reliability_stdout.log"
$stderrLog = Join-Path $backendDir "qa_reliability_stderr.log"

function Start-Backend {
    $script:BackendProc = Start-Process -FilePath "dotnet" -ArgumentList "run --urls http://localhost:5278" -WorkingDirectory $backendDir -PassThru -RedirectStandardOutput $stdoutLog -RedirectStandardError $stderrLog
    $ready = $false
    for ($i = 0; $i -lt 40; $i++) {
        Start-Sleep -Milliseconds 500
        try {
            $openapi = Invoke-WebRequest -Uri "http://localhost:5278/openapi/v1.json" -SkipHttpErrorCheck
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
        throw "Backend not ready"
    }
}

function Stop-Backend {
    if ($script:BackendProc -and -not $script:BackendProc.HasExited) {
        Stop-Process -Id $script:BackendProc.Id -Force
    }
}

function Invoke-Api {
    param([string]$Method, [string]$Path, $Body = $null, [string]$Token = "")
    $uri = "http://localhost:5278/api$Path"
    $headers = @{}
    if ($Token) { $headers["Authorization"] = "Bearer $Token" }
    if ($null -ne $Body) {
        $json = $Body | ConvertTo-Json -Depth 20
        $resp = Invoke-WebRequest -Uri $uri -Method $Method -Headers $headers -ContentType "application/json" -Body $json -SkipHttpErrorCheck
    } else {
        $resp = Invoke-WebRequest -Uri $uri -Method $Method -Headers $headers -SkipHttpErrorCheck
    }
    $parsed = $null
    if ($resp.Content) {
        try { $parsed = $resp.Content | ConvertFrom-Json -Depth 20 } catch { $parsed = $null }
    }
    [pscustomobject]@{ Status = [int]$resp.StatusCode; Json = $parsed; Raw = $resp.Content }
}

try {
    Start-Backend

    $email = "rel_$([DateTime]::UtcNow.ToString('yyyyMMddHHmmssfff'))@example.com"
    $reg = Invoke-Api -Method POST -Path "/auth/register" -Body @{
        email       = $email
        password    = "Passw0rdA"
        displayName = "Reliability User"
    }
    $token = $reg.Json.accessToken

    $account = Invoke-Api -Method POST -Path "/accounts" -Token $token -Body @{
        name           = "Reliability Account"
        type           = "BankAccount"
        openingBalance = 5000
        institutionName = "Rel Bank"
    }
    $accountId = $account.Json.id

    $categories = Invoke-Api -Method GET -Path "/categories" -Token $token
    $expenseCategoryId = ($categories.Json | Where-Object { $_.type -eq "Expense" } | Select-Object -First 1).id
    $today = [DateTime]::UtcNow.ToString("yyyy-MM-dd")

    $recurring = Invoke-Api -Method POST -Path "/recurring" -Token $token -Body @{
        title                = "Reliability Subscription"
        type                 = "Expense"
        amount               = 123
        categoryId           = $expenseCategoryId
        accountId            = $accountId
        frequency            = "Monthly"
        startDate            = $today
        nextRunDate          = $today
        autoCreateTransaction = $true
        isPaused             = $false
    }
    $recurringId = $recurring.Json.id

    $beforeRecurring = Invoke-Api -Method GET -Path "/recurring" -Token $token
    $beforeRecurringItem = $beforeRecurring.Json | Where-Object { $_.id -eq $recurringId } | Select-Object -First 1
    $before = Invoke-Api -Method GET -Path "/transactions?page=1&pageSize=50&search=Reliability%20Subscription" -Token $token
    $beforeCount = $before.Json.totalCount

    Stop-Backend
    Start-Sleep -Milliseconds 1000
    Start-Backend
    Start-Sleep -Seconds 5

    $login = Invoke-Api -Method POST -Path "/auth/login" -Body @{
        email    = $email
        password = "Passw0rdA"
    }
    $token2 = $login.Json.accessToken

    $afterRecurring = Invoke-Api -Method GET -Path "/recurring" -Token $token2
    $afterRecurringItem = $afterRecurring.Json | Where-Object { $_.id -eq $recurringId } | Select-Object -First 1
    $after = Invoke-Api -Method GET -Path "/transactions?page=1&pageSize=50&search=Reliability%20Subscription" -Token $token2
    $afterCount = $after.Json.totalCount
    $createdByWorker = ($afterCount -gt $beforeCount)

    [pscustomobject]@{
        RecurringId               = $recurringId
        RecurringBeforeRestart    = $beforeRecurringItem
        RecurringAfterRestart     = $afterRecurringItem
        TransactionsBeforeRestart = $beforeCount
        TransactionsAfterRestart  = $afterCount
        WorkerGeneratedOnRestart  = $createdByWorker
    } | ConvertTo-Json -Depth 10
}
finally {
    Stop-Backend
}
