$ErrorActionPreference = "Stop"

$backendDir = "D:\Personal Finance Tracker\backend"
$stdoutLog = Join-Path $backendDir "qa_stress_stdout.log"
$stderrLog = Join-Path $backendDir "qa_stress_stderr.log"

function Start-Backend {
    $script:BackendProc = Start-Process -FilePath "dotnet" -ArgumentList "run --urls http://localhost:5278" -WorkingDirectory $backendDir -PassThru -RedirectStandardOutput $stdoutLog -RedirectStandardError $stderrLog
    $ready = $false
    for ($i = 0; $i -lt 50; $i++) {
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
        if ($script:BackendProc.HasExited) {
            break
        }
    }
    if (-not $ready) { throw "Backend not ready." }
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

function Get-P95 {
    param([double[]]$Values)
    if ($Values.Count -eq 0) { return 0 }
    $sorted = $Values | Sort-Object
    $idx = [Math]::Ceiling(0.95 * $sorted.Count) - 1
    if ($idx -lt 0) { $idx = 0 }
    [Math]::Round($sorted[$idx], 2)
}

function Run-ConcurrentRound {
    param(
        [string]$Path,
        [string]$Token,
        [int]$Requests,
        [int]$Throttle
    )

    $runs = 1..$Requests | ForEach-Object -Parallel {
        $sw = [System.Diagnostics.Stopwatch]::StartNew()
        $status = 0
        try {
            $resp = Invoke-WebRequest -Uri ("http://localhost:5278/api" + $using:Path) -Headers @{ Authorization = "Bearer $using:Token" } -SkipHttpErrorCheck -TimeoutSec 30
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
    $successRate = [Math]::Round(($success / $Requests) * 100, 2)

    [pscustomobject]@{
        Requests    = $Requests
        Throttle    = $Throttle
        Success     = $success
        Failed      = $failed
        SuccessRate = $successRate
        AvgMs       = [Math]::Round(($times | Measure-Object -Average).Average, 2)
        MinMs       = [Math]::Round(($times | Measure-Object -Minimum).Minimum, 2)
        MaxMs       = [Math]::Round(($times | Measure-Object -Maximum).Maximum, 2)
        P95Ms       = Get-P95 -Values $times
    }
}

try {
    Start-Backend

    $email = "stress_$([DateTime]::UtcNow.ToString('yyyyMMddHHmmssfff'))@example.com"
    $reg = Invoke-Api -Method POST -Path "/auth/register" -Body @{
        email       = $email
        password    = "Passw0rdA"
        displayName = "Stress User"
    }
    $token = $reg.Json.accessToken

    $account = Invoke-Api -Method POST -Path "/accounts" -Token $token -Body @{
        name           = "Stress Account"
        type           = "BankAccount"
        openingBalance = 20000
        institutionName = "Stress Bank"
    }
    $accountId = $account.Json.id

    $categories = Invoke-Api -Method GET -Path "/categories" -Token $token
    $expenseCategoryId = ($categories.Json | Where-Object { $_.type -eq "Expense" } | Select-Object -First 1).id

    for ($i = 0; $i -lt 200; $i++) {
        Invoke-Api -Method POST -Path "/transactions" -Token $token -Body @{
            type      = "Expense"
            amount    = 10 + ($i % 7)
            date      = [DateTime]::UtcNow.ToString("yyyy-MM-dd")
            accountId = $accountId
            categoryId = $expenseCategoryId
            merchant  = "Stress Seed $i"
            note      = "Stress Seed"
            tags      = @("stress")
        } | Out-Null
    }

    $plan = @(
        @{Requests=600; Throttle=30},
        @{Requests=1200; Throttle=60},
        @{Requests=2000; Throttle=100},
        @{Requests=3000; Throttle=150}
    )

    $rounds = New-Object System.Collections.Generic.List[object]
    $breakDetected = $false
    $breakRound = $null
    $recovery = $null

    foreach ($step in $plan) {
        $round = Run-ConcurrentRound -Path "/dashboard/summary" -Token $token -Requests $step.Requests -Throttle $step.Throttle
        $rounds.Add($round)

        $isBroken = ($round.SuccessRate -lt 99.0) -or ($round.P95Ms -gt 2000) -or ($round.MaxMs -gt 5000)
        if ($isBroken -and -not $breakDetected) {
            $breakDetected = $true
            $breakRound = $round

            Start-Sleep -Seconds 10
            $recovery = Run-ConcurrentRound -Path "/dashboard/summary" -Token $token -Requests 300 -Throttle 20
            break
        }
    }

    if (-not $breakDetected) {
        Start-Sleep -Seconds 5
        $recovery = Run-ConcurrentRound -Path "/dashboard/summary" -Token $token -Requests 300 -Throttle 20
    }

    [pscustomobject]@{
        Timestamp          = [DateTime]::UtcNow.ToString("o")
        BreakDetected      = $breakDetected
        BreakCriteria      = "SuccessRate<99 OR P95>2000ms OR Max>5000ms"
        BreakRound         = $breakRound
        Rounds             = $rounds
        RecoveryProbeRound = $recovery
    } | ConvertTo-Json -Depth 20
}
finally {
    Stop-Backend
}
