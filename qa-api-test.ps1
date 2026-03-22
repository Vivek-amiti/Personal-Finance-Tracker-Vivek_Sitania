$ErrorActionPreference = "Stop"

$backendDir = "D:\Personal Finance Tracker\backend"
$stdoutLog = Join-Path $backendDir "qa_backend_stdout.log"
$stderrLog = Join-Path $backendDir "qa_backend_stderr.log"

if (Test-Path $stdoutLog) {
    Remove-Item $stdoutLog -Force
}
if (Test-Path $stderrLog) {
    Remove-Item $stderrLog -Force
}

$proc = Start-Process -FilePath "dotnet" -ArgumentList "run --urls http://localhost:5278" -WorkingDirectory $backendDir -PassThru -RedirectStandardOutput $stdoutLog -RedirectStandardError $stderrLog

$results = [System.Collections.Generic.List[object]]::new()

function Add-Result {
    param([string]$Name, [bool]$Passed, [string]$Detail)
    $results.Add([pscustomobject]@{
            Name   = $Name
            Passed = $Passed
            Detail = $Detail
        })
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

    return [pscustomobject]@{
        Status  = [int]$response.StatusCode
        Json    = $parsed
        Raw     = $response.Content
        Headers = $response.Headers
    }
}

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
            # wait until backend starts
        }

        if ($proc.HasExited) {
            break
        }
    }

    if (-not $ready) {
        Add-Result -Name "API startup" -Passed $false -Detail "Backend did not become ready on /openapi/v1.json"
        throw "API startup failed"
    }

    Add-Result -Name "API startup" -Passed $true -Detail "Backend responded on /openapi/v1.json"

    $unauthorizedAccounts = Invoke-Api -Method GET -Path "/accounts"
    Add-Result -Name "Unauthorized protection /accounts" -Passed ($unauthorizedAccounts.Status -eq 401) -Detail "Status=$($unauthorizedAccounts.Status)"

    $email = "qa_$([DateTime]::UtcNow.ToString('yyyyMMddHHmmssfff'))@example.com"
    $register = Invoke-Api -Method POST -Path "/auth/register" -Body @{
        email       = $email
        password    = "Passw0rdA"
        displayName = "QA User"
    }
    $registerOk = $register.Status -eq 200 -and $null -ne $register.Json -and [string]::IsNullOrWhiteSpace($register.Json.accessToken) -eq $false
    Add-Result -Name "Auth register" -Passed $registerOk -Detail "Status=$($register.Status)"

    $login = Invoke-Api -Method POST -Path "/auth/login" -Body @{
        email    = $email
        password = "Passw0rdA"
    }
    $loginOk = $login.Status -eq 200 -and $null -ne $login.Json -and [string]::IsNullOrWhiteSpace($login.Json.accessToken) -eq $false
    Add-Result -Name "Auth login" -Passed $loginOk -Detail "Status=$($login.Status)"

    $refresh = Invoke-Api -Method POST -Path "/auth/refresh" -Body @{
        email        = $email
        refreshToken = $login.Json.refreshToken
    }
    Add-Result -Name "Auth refresh token" -Passed ($refresh.Status -eq 200 -and [string]::IsNullOrWhiteSpace($refresh.Json.accessToken) -eq $false) -Detail "Status=$($refresh.Status)"

    $forgot = Invoke-Api -Method POST -Path "/auth/forgot-password" -Body @{ email = $email }
    $forgotOk = $forgot.Status -eq 200 -and $null -ne $forgot.Json -and [string]::IsNullOrWhiteSpace($forgot.Json.resetToken) -eq $false
    Add-Result -Name "Auth forgot password" -Passed $forgotOk -Detail "Status=$($forgot.Status)"

    $reset = Invoke-Api -Method POST -Path "/auth/reset-password" -Body @{
        email      = $email
        resetToken = $forgot.Json.resetToken
        newPassword = "NewPassw0rdA"
    }
    Add-Result -Name "Auth reset password" -Passed ($reset.Status -eq 200) -Detail "Status=$($reset.Status)"

    $loginNewPassword = Invoke-Api -Method POST -Path "/auth/login" -Body @{
        email    = $email
        password = "NewPassw0rdA"
    }
    Add-Result -Name "Auth login with reset password" -Passed ($loginNewPassword.Status -eq 200) -Detail "Status=$($loginNewPassword.Status)"

    $token = $loginNewPassword.Json.accessToken

    $createAccount1 = Invoke-Api -Method POST -Path "/accounts" -Token $token -Body @{
        name           = "QA Checking"
        type           = "BankAccount"
        openingBalance = 5000
        institutionName = "QA Bank"
    }
    $account1Id = $createAccount1.Json.id
    Add-Result -Name "Accounts create source account" -Passed ($createAccount1.Status -eq 201 -and $account1Id) -Detail "Status=$($createAccount1.Status)"

    $createAccount2 = Invoke-Api -Method POST -Path "/accounts" -Token $token -Body @{
        name           = "QA Savings"
        type           = "SavingsAccount"
        openingBalance = 1000
        institutionName = "QA Bank"
    }
    $account2Id = $createAccount2.Json.id
    Add-Result -Name "Accounts create destination account" -Passed ($createAccount2.Status -eq 201 -and $account2Id) -Detail "Status=$($createAccount2.Status)"

    $accountsGet = Invoke-Api -Method GET -Path "/accounts" -Token $token
    Add-Result -Name "Accounts list" -Passed ($accountsGet.Status -eq 200 -and $accountsGet.Json.Count -ge 2) -Detail "Status=$($accountsGet.Status), Count=$($accountsGet.Json.Count)"

    $transferSameAccount = Invoke-Api -Method POST -Path "/accounts/transfer" -Token $token -Body @{
        fromAccountId = $account1Id
        toAccountId   = $account1Id
        amount        = 10
        note          = "invalid transfer test"
    }
    Add-Result -Name "Accounts transfer validation same account" -Passed ($transferSameAccount.Status -eq 400) -Detail "Status=$($transferSameAccount.Status)"

    $categoriesGet = Invoke-Api -Method GET -Path "/categories" -Token $token
    $expenseCategoryId = ($categoriesGet.Json | Where-Object { $_.type -eq "Expense" } | Select-Object -First 1).id
    $incomeCategoryId = ($categoriesGet.Json | Where-Object { $_.type -eq "Income" } | Select-Object -First 1).id
    Add-Result -Name "Categories list defaults" -Passed ($categoriesGet.Status -eq 200 -and $categoriesGet.Json.Count -ge 10) -Detail "Status=$($categoriesGet.Status), Count=$($categoriesGet.Json.Count)"

    $createCustomCategory = Invoke-Api -Method POST -Path "/categories" -Token $token -Body @{
        name       = "QA Custom Expense"
        type       = "Expense"
        color      = "#123456"
        icon       = "qa"
        isArchived = $false
    }
    $customCategoryId = $createCustomCategory.Json.id
    Add-Result -Name "Categories create custom" -Passed ($createCustomCategory.Status -eq 201 -and $customCategoryId) -Detail "Status=$($createCustomCategory.Status)"

    $updateCustomCategory = Invoke-Api -Method PUT -Path "/categories/$customCategoryId" -Token $token -Body @{
        name       = "QA Custom Expense Updated"
        type       = "Expense"
        color      = "#654321"
        icon       = "qa2"
        isArchived = $false
    }
    Add-Result -Name "Categories update custom" -Passed ($updateCustomCategory.Status -eq 200) -Detail "Status=$($updateCustomCategory.Status)"

    $defaultCategory = $categoriesGet.Json | Where-Object { $null -eq $_.userId } | Select-Object -First 1
    $updateDefaultCategory = Invoke-Api -Method PUT -Path "/categories/$($defaultCategory.id)" -Token $token -Body @{
        name       = "Should Fail"
        type       = $defaultCategory.type
        color      = $defaultCategory.color
        icon       = $defaultCategory.icon
        isArchived = $false
    }
    Add-Result -Name "Categories protect default from update" -Passed ($updateDefaultCategory.Status -eq 400) -Detail "Status=$($updateDefaultCategory.Status)"

    $invalidTransaction = Invoke-Api -Method POST -Path "/transactions" -Token $token -Body @{
        type      = "Expense"
        amount    = -10
        date      = [DateTime]::UtcNow.ToString("yyyy-MM-dd")
        accountId = $account1Id
        categoryId = $expenseCategoryId
        merchant  = "Invalid"
        note      = "Negative amount"
        tags      = @("qa")
    }
    Add-Result -Name "Transactions validation negative amount" -Passed ($invalidTransaction.Status -eq 400) -Detail "Status=$($invalidTransaction.Status)"

    $incomeTxn = Invoke-Api -Method POST -Path "/transactions" -Token $token -Body @{
        type      = "Income"
        amount    = 1000
        date      = [DateTime]::UtcNow.ToString("yyyy-MM-dd")
        accountId = $account1Id
        categoryId = $incomeCategoryId
        merchant  = "QA Salary"
        note      = "QA income"
        tags      = @("salary", "qa")
    }
    $incomeTxnId = $incomeTxn.Json.id
    Add-Result -Name "Transactions create income" -Passed ($incomeTxn.Status -eq 201 -and $incomeTxnId) -Detail "Status=$($incomeTxn.Status)"

    $expenseTxn = Invoke-Api -Method POST -Path "/transactions" -Token $token -Body @{
        type      = "Expense"
        amount    = 150
        date      = [DateTime]::UtcNow.ToString("yyyy-MM-dd")
        accountId = $account1Id
        categoryId = $expenseCategoryId
        merchant  = "QA Grocery"
        note      = "QA expense"
        tags      = @("food", "qa")
    }
    $expenseTxnId = $expenseTxn.Json.id
    Add-Result -Name "Transactions create expense" -Passed ($expenseTxn.Status -eq 201 -and $expenseTxnId) -Detail "Status=$($expenseTxn.Status)"

    $transferTxn = Invoke-Api -Method POST -Path "/transactions" -Token $token -Body @{
        type                = "Transfer"
        amount              = 200
        date                = [DateTime]::UtcNow.ToString("yyyy-MM-dd")
        accountId           = $account1Id
        destinationAccountId = $account2Id
        merchant            = "QA Transfer"
        note                = "QA transfer"
        tags                = @("transfer", "qa")
    }
    $transferTxnId = $transferTxn.Json.id
    Add-Result -Name "Transactions create transfer" -Passed ($transferTxn.Status -eq 201 -and $transferTxnId) -Detail "Status=$($transferTxn.Status)"

    $transactionsList = Invoke-Api -Method GET -Path "/transactions?page=1&pageSize=20" -Token $token
    Add-Result -Name "Transactions list with pagination" -Passed ($transactionsList.Status -eq 200 -and $transactionsList.Json.totalCount -ge 3) -Detail "Status=$($transactionsList.Status), Total=$($transactionsList.Json.totalCount)"

    $transactionsSearch = Invoke-Api -Method GET -Path "/transactions?page=1&pageSize=20&search=Salary" -Token $token
    $searchHit = $transactionsSearch.Json.items | Where-Object { $_.merchant -eq "QA Salary" } | Select-Object -First 1
    Add-Result -Name "Transactions search filter" -Passed ($transactionsSearch.Status -eq 200 -and $null -ne $searchHit) -Detail "Status=$($transactionsSearch.Status), Hits=$($transactionsSearch.Json.items.Count)"

    $updateExpenseTxn = Invoke-Api -Method PUT -Path "/transactions/$expenseTxnId" -Token $token -Body @{
        type      = "Expense"
        amount    = 180
        date      = [DateTime]::UtcNow.ToString("yyyy-MM-dd")
        accountId = $account1Id
        categoryId = $expenseCategoryId
        merchant  = "QA Grocery Updated"
        note      = "QA expense updated"
        tags      = @("food", "qa", "updated")
    }
    Add-Result -Name "Transactions update" -Passed ($updateExpenseTxn.Status -eq 200 -and $updateExpenseTxn.Json.amount -eq 180) -Detail "Status=$($updateExpenseTxn.Status)"

    $deleteIncomeTxn = Invoke-Api -Method DELETE -Path "/transactions/$incomeTxnId" -Token $token
    Add-Result -Name "Transactions delete" -Passed ($deleteIncomeTxn.Status -eq 204) -Detail "Status=$($deleteIncomeTxn.Status)"

    $year = [DateTime]::UtcNow.Year
    $month = [DateTime]::UtcNow.Month
    $createBudget = Invoke-Api -Method POST -Path "/budgets" -Token $token -Body @{
        categoryId          = $expenseCategoryId
        month               = $month
        year                = $year
        amount              = 500
        alertThresholdPercent = 80
    }
    $budgetId = $createBudget.Json.id
    Add-Result -Name "Budgets create" -Passed ($createBudget.Status -eq 201 -and $budgetId) -Detail "Status=$($createBudget.Status)"

    $duplicateBudget = Invoke-Api -Method POST -Path "/budgets" -Token $token -Body @{
        categoryId          = $expenseCategoryId
        month               = $month
        year                = $year
        amount              = 600
        alertThresholdPercent = 80
    }
    Add-Result -Name "Budgets unique per month/category" -Passed ($duplicateBudget.Status -eq 409) -Detail "Status=$($duplicateBudget.Status)"

    $budgetsList = Invoke-Api -Method GET -Path "/budgets?month=$month&year=$year" -Token $token
    $budgetRow = $budgetsList.Json | Where-Object { $_.id -eq $budgetId } | Select-Object -First 1
    Add-Result -Name "Budgets list and spent calculation" -Passed ($budgetsList.Status -eq 200 -and $null -ne $budgetRow) -Detail "Status=$($budgetsList.Status), Usage=$($budgetRow.usagePercent)"

    $updateBudget = Invoke-Api -Method PUT -Path "/budgets/$budgetId" -Token $token -Body @{
        categoryId          = $expenseCategoryId
        month               = $month
        year                = $year
        amount              = 700
        alertThresholdPercent = 120
    }
    Add-Result -Name "Budgets update" -Passed ($updateBudget.Status -eq 200 -and $updateBudget.Json.amount -eq 700) -Detail "Status=$($updateBudget.Status)"

    $createGoal = Invoke-Api -Method POST -Path "/goals" -Token $token -Body @{
        name          = "QA Emergency Fund"
        targetAmount  = 1000
        currentAmount = 100
        targetDate    = [DateTime]::UtcNow.AddMonths(2).ToString("yyyy-MM-dd")
        linkedAccountId = $account1Id
        status        = "Active"
    }
    $goalId = $createGoal.Json.id
    Add-Result -Name "Goals create" -Passed ($createGoal.Status -eq 201 -and $goalId) -Detail "Status=$($createGoal.Status)"

    $goalContribute = Invoke-Api -Method POST -Path "/goals/$goalId/contribute" -Token $token -Body @{
        amount    = 50
        accountId = $account1Id
    }
    Add-Result -Name "Goals contribute" -Passed ($goalContribute.Status -eq 200 -and $goalContribute.Json.currentAmount -ge 150) -Detail "Status=$($goalContribute.Status)"

    $goalContributeInsufficient = Invoke-Api -Method POST -Path "/goals/$goalId/contribute" -Token $token -Body @{
        amount    = 999999
        accountId = $account1Id
    }
    Add-Result -Name "Goals contribute insufficient account balance validation" -Passed ($goalContributeInsufficient.Status -eq 400) -Detail "Status=$($goalContributeInsufficient.Status)"

    $goalWithdraw = Invoke-Api -Method POST -Path "/goals/$goalId/withdraw" -Token $token -Body @{
        amount    = 25
        accountId = $account1Id
    }
    Add-Result -Name "Goals withdraw" -Passed ($goalWithdraw.Status -eq 200) -Detail "Status=$($goalWithdraw.Status)"

    $goalsList = Invoke-Api -Method GET -Path "/goals" -Token $token
    Add-Result -Name "Goals list" -Passed ($goalsList.Status -eq 200 -and ($goalsList.Json | Where-Object { $_.id -eq $goalId }).Count -eq 1) -Detail "Status=$($goalsList.Status), Count=$($goalsList.Json.Count)"

    $today = [DateTime]::UtcNow.ToString("yyyy-MM-dd")
    $createRecurring = Invoke-Api -Method POST -Path "/recurring" -Token $token -Body @{
        title                = "QA Netflix"
        type                 = "Expense"
        amount               = 199
        categoryId           = $expenseCategoryId
        accountId            = $account1Id
        frequency            = "Monthly"
        startDate            = $today
        nextRunDate          = $today
        autoCreateTransaction = $true
        isPaused             = $false
    }
    $recurringId = $createRecurring.Json.id
    Add-Result -Name "Recurring create" -Passed ($createRecurring.Status -eq 201 -and $recurringId) -Detail "Status=$($createRecurring.Status)"

    $recurringList = Invoke-Api -Method GET -Path "/recurring" -Token $token
    Add-Result -Name "Recurring list" -Passed ($recurringList.Status -eq 200 -and ($recurringList.Json | Where-Object { $_.id -eq $recurringId }).Count -eq 1) -Detail "Status=$($recurringList.Status), Count=$($recurringList.Json.Count)"

    $dashboard = Invoke-Api -Method GET -Path "/dashboard/summary" -Token $token
    $dashboardHasRecurring = $dashboard.Status -eq 200 -and $null -ne $dashboard.Json.upcomingRecurring
    Add-Result -Name "Dashboard summary" -Passed $dashboardHasRecurring -Detail "Status=$($dashboard.Status), UpcomingRecurringCount=$($dashboard.Json.upcomingRecurring.Count)"

    $updateRecurring = Invoke-Api -Method PUT -Path "/recurring/$recurringId" -Token $token -Body @{
        title                = "QA Netflix Updated"
        type                 = "Expense"
        amount               = 210
        categoryId           = $expenseCategoryId
        accountId            = $account1Id
        frequency            = "Monthly"
        startDate            = $today
        nextRunDate          = $today
        autoCreateTransaction = $true
        isPaused             = $true
    }
    Add-Result -Name "Recurring update" -Passed ($updateRecurring.Status -eq 200 -and $updateRecurring.Json.isPaused -eq $true) -Detail "Status=$($updateRecurring.Status)"

    $categorySpendReport = Invoke-Api -Method GET -Path "/reports/category-spend?fromDate=$today&toDate=$today" -Token $token
    Add-Result -Name "Reports category spend" -Passed ($categorySpendReport.Status -eq 200) -Detail "Status=$($categorySpendReport.Status), Rows=$($categorySpendReport.Json.Count)"

    $incomeExpenseReport = Invoke-Api -Method GET -Path "/reports/income-vs-expense?fromDate=$today&toDate=$today" -Token $token
    Add-Result -Name "Reports income vs expense" -Passed ($incomeExpenseReport.Status -eq 200) -Detail "Status=$($incomeExpenseReport.Status), Rows=$($incomeExpenseReport.Json.Count)"

    $accountTrendReport = Invoke-Api -Method GET -Path "/reports/account-balance-trend" -Token $token
    Add-Result -Name "Reports account balance trend" -Passed ($accountTrendReport.Status -eq 200 -and $accountTrendReport.Json.Count -ge 2) -Detail "Status=$($accountTrendReport.Status), Rows=$($accountTrendReport.Json.Count)"

    $csvResp = Invoke-WebRequest -Uri "http://localhost:5278/api/reports/export-csv?fromDate=$today&toDate=$today" -Method GET -Headers @{ Authorization = "Bearer $token" } -SkipHttpErrorCheck
    $csvOk = ([int]$csvResp.StatusCode -eq 200) -and ($csvResp.Content -like "Date,Type,Amount,Account,Category,Merchant,Note*")
    Add-Result -Name "Reports CSV export" -Passed $csvOk -Detail "Status=$([int]$csvResp.StatusCode), ContentType=$($csvResp.Headers['Content-Type'])"

    $deleteRecurring = Invoke-Api -Method DELETE -Path "/recurring/$recurringId" -Token $token
    Add-Result -Name "Recurring delete" -Passed ($deleteRecurring.Status -eq 204) -Detail "Status=$($deleteRecurring.Status)"

    $deleteBudget = Invoke-Api -Method DELETE -Path "/budgets/$budgetId" -Token $token
    Add-Result -Name "Budgets delete" -Passed ($deleteBudget.Status -eq 204) -Detail "Status=$($deleteBudget.Status)"

    $deleteCustomCategory = Invoke-Api -Method DELETE -Path "/categories/$customCategoryId" -Token $token
    Add-Result -Name "Categories delete custom" -Passed ($deleteCustomCategory.Status -eq 204) -Detail "Status=$($deleteCustomCategory.Status)"

    $secondEmail = "qa_other_$([DateTime]::UtcNow.ToString('yyyyMMddHHmmssfff'))@example.com"
    $registerSecond = Invoke-Api -Method POST -Path "/auth/register" -Body @{
        email       = $secondEmail
        password    = "Passw0rdA"
        displayName = "QA Other"
    }
    $secondToken = $registerSecond.Json.accessToken

    $crossUserAccountUpdate = Invoke-Api -Method PUT -Path "/accounts/$account1Id" -Token $secondToken -Body @{
        name           = "Hacked Name"
        type           = "BankAccount"
        openingBalance = 1
        institutionName = "X"
    }
    Add-Result -Name "Security user scoping accounts" -Passed ($crossUserAccountUpdate.Status -eq 404) -Detail "Status=$($crossUserAccountUpdate.Status)"
}
finally {
    if ($proc -and -not $proc.HasExited) {
        Stop-Process -Id $proc.Id -Force
    }
}

$passed = ($results | Where-Object { $_.Passed }).Count
$failed = ($results | Where-Object { -not $_.Passed }).Count

[pscustomobject]@{
    Summary = [pscustomobject]@{
        Total  = $results.Count
        Passed = $passed
        Failed = $failed
    }
    Results = $results
} | ConvertTo-Json -Depth 8
