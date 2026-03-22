$ErrorActionPreference = "Stop"

$frontendDir = "D:\Personal Finance Tracker\frontend"
$stdout = Join-Path $frontendDir "qa_preview_stdout.log"
$stderr = Join-Path $frontendDir "qa_preview_stderr.log"

$proc = Start-Process -FilePath "npm.cmd" -ArgumentList "run preview -- --host 127.0.0.1 --port 4173" -WorkingDirectory $frontendDir -PassThru -RedirectStandardOutput $stdout -RedirectStandardError $stderr

try {
    $ready = $false
    for ($i = 0; $i -lt 40; $i++) {
        Start-Sleep -Milliseconds 500
        try {
            $indexResponse = Invoke-WebRequest -Uri "http://127.0.0.1:4173/" -SkipHttpErrorCheck
            if ([int]$indexResponse.StatusCode -eq 200) {
                $ready = $true
                break
            }
        }
        catch {
            # wait
        }
    }

    if (-not $ready) {
        throw "Frontend preview not ready"
    }

    $routes = @("/", "/login", "/signup", "/forgot-password", "/reset-password", "/transactions", "/reports")
    $results = foreach ($route in $routes) {
        $response = Invoke-WebRequest -Uri ("http://127.0.0.1:4173" + $route) -SkipHttpErrorCheck
        [pscustomobject]@{
            Route   = $route
            Status  = [int]$response.StatusCode
            HasRoot = ($response.Content -like "*<div id=`"app`"></div>*")
        }
    }

    $results | ConvertTo-Json -Depth 5
}
finally {
    if ($proc -and -not $proc.HasExited) {
        Stop-Process -Id $proc.Id -Force
    }
}
