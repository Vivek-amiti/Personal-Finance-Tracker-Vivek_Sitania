# Personal Finance Tracker - Product Specification

## 1\. Product Overview

**Product name:** Personal Finance Tracker  
**Platform:** Web application  
**Primary stack:** React + ASP.NET Core + PostgreSQL. Since this is the first hackathon, you can also use Java and Spring Boot instead of .NET.  
**Primary users:** Individuals who want to track income, expenses, budgets, savings goals, and recurring payments.

### 1.1 Goal

Build a full-stack personal finance app that helps users: - record income and expenses quickly - understand where money is going - manage monthly budgets - track savings goals - review trends and recurring payments

### 1.2 Success Criteria

A user should be able to: - create an account and log in - add a transaction in under 15 seconds - view current month spending by category - compare budget vs actual spending - identify recurring payments and upcoming bills - view simple trend charts over time

## 2\. Product Scope

### 2.1 In Scope for V1

- Authentication
- Dashboard
- Transactions CRUD
- Categories CRUD
- Monthly budgets
- Savings goals
- Recurring transactions
- Accounts/wallets (cash, bank, card)
- Reporting and charts
- Search and filters
- Responsive UI for desktop and mobile web

### 2.2 Out of Scope for V1

- Open banking integrations
- Investment portfolio tracking
- Tax filing support
- Multi-currency conversion automation
- Shared family accounts with advanced permissions
- AI-driven financial advice

## 3\. User Personas

### Persona A: Young Professional

Needs quick transaction logging, monthly budget control, and spending insights.

### Persona B: Freelancer

Needs multiple income sources, expense categorization, and monthly cash flow visibility.

### Persona C: Goal-Oriented Saver

Needs savings goals, progress tracking, and recurring contribution reminders.

## 4\. Key User Stories

### Authentication

- As a new user, I want to sign up with email and password so I can access my data securely.
- As a returning user, I want to log in and stay signed in.

### Transactions

- As a user, I want to add income and expense transactions.
- As a user, I want to edit or delete incorrect transactions.
- As a user, I want to tag transactions to categories and accounts.

### Budgeting

- As a user, I want to set a monthly budget per category.
- As a user, I want to see whether I am over or under budget.

### Reporting

- As a user, I want to see charts for spending trends.
- As a user, I want to see top spending categories.

### Goals

- As a user, I want to create savings goals with target amounts and deadlines.
- As a user, I want to track goal progress.

### Recurring Payments

- As a user, I want to define recurring bills and subscriptions.
- As a user, I want to see upcoming recurring expenses.

## 5\. Information Architecture

### Main Navigation

- Dashboard
- Transactions
- Budgets
- Goals
- Reports
- Recurring
- Accounts
- Settings

### Secondary Navigation / Utilities

- Global Add Transaction button
- Search
- Date range picker
- Notifications
- User profile menu

## 6\. Functional Requirements

## 6.1 Authentication

### Features

- Sign up with email, password, display name
- Log in / log out
- Forgot password flow
- JWT-based authentication
- Refresh token support

### Validation

- Email must be unique
- Password minimum 8 characters
- Password must include upper/lowercase and number

### Screens

- Sign Up
- Login
- Forgot Password
- Reset Password

## 6.2 Dashboard

### Purpose

Give the user a one-screen financial summary.

### Widgets

- Current month income
- Current month expense
- Net balance
- Budget progress cards
- Spending by category chart
- Income vs expense trend chart
- Recent transactions list
- Upcoming recurring payments
- Savings goal progress summary

### Actions

- Add transaction
- View all transactions
- Create budget
- Add recurring bill
- Update goal contribution

## 6.3 Transactions Module

### Transaction Fields

- id
- userId
- accountId
- type (income, expense, transfer)
- amount
- date
- categoryId
- note
- merchant
- paymentMethod
- recurringTransactionId (optional)
- tags
- createdAt
- updatedAt

### Features

- Create transaction
- Edit transaction
- Delete transaction
- Filter by date, category, amount, type, account
- Search by merchant or note
- Bulk delete / bulk categorize (optional V1.1)
- Pagination / infinite scroll

### Edge Cases

- Prevent negative amount input
- Support back-dated entries
- Transfer transactions affect two accounts

## 6.4 Categories Module

### Default Categories

**Expense:** Food, Rent, Utilities, Transport, Entertainment, Shopping, Health, Education, Travel, Subscriptions, Miscellaneous  
**Income:** Salary, Freelance, Bonus, Investment, Gift, Refund, Other

### Features

- Add custom category
- Edit category icon and color
- Archive category
- Separate income and expense categories

## 6.5 Accounts Module

### Account Types

- Bank account
- Credit card
- Cash wallet
- Savings account

### Fields

- id
- userId
- name
- type
- openingBalance
- currentBalance
- institutionName
- lastUpdatedAt

### Features

- Create account
- View balance by account
- Transfer funds between accounts

## 6.6 Budgets Module

### Budget Fields

- id
- userId
- categoryId
- month
- year
- amount
- alertThresholdPercent

### Features

- Set monthly budget by category
- View budget vs actual spend
- Alert when 80%, 100%, 120% exceeded
- Duplicate last month budget

## 6.7 Goals Module

### Goal Fields

- id
- userId
- name
- targetAmount
- currentAmount
- targetDate
- linkedAccountId (optional)
- icon
- color
- status

### Features

- Create savings goal
- Add contribution
- Withdraw from goal
- Track progress
- Mark goal completed

## 6.8 Recurring Transactions Module

### Fields

- id
- userId
- title
- type
- amount
- categoryId
- accountId
- frequency (daily, weekly, monthly, yearly)
- startDate
- endDate
- nextRunDate
- autoCreateTransaction (bool)

### Features

- Create subscription or recurring salary
- Show next due date
- Auto-generate transaction with scheduled job
- Pause or delete recurring item

## 6.9 Reports Module

### Reports

- Monthly spending report
- Category breakdown
- Income vs expense trend
- Account balance trend
- Savings progress

### Filters

- Date range
- Account
- Category
- Transaction type

### Export

- CSV export
- PDF export (V1.1)

## 7\. Non-Functional Requirements

### Performance

- Dashboard load under 2 seconds for normal users
- API pagination for large transaction volumes

### Security

- JWT auth
- Password hashing with bcrypt/Argon2
- Rate limit login endpoints
- Server-side validation for all financial inputs

### Reliability

- Daily backups
- Transaction-safe balance updates

### Accessibility

- Keyboard navigable
- Color contrast AA-compliant
- Labels for form fields and chart summaries

### Responsiveness

- Desktop: full analytics layout
- Tablet: collapsed side nav
- Mobile: stacked cards, bottom action button

## 8\. UI / UX Design System

## 8.1 Design Principles

- Clean, calm, finance-friendly visual style
- Emphasis on clarity over decoration
- Fast data entry with minimal friction
- Strong hierarchy for numbers and charts

## 8.2 Visual Style

- **Primary color:** Deep blue or indigo
- **Success color:** Green
- **Warning color:** Amber
- **Danger color:** Red
- **Background:** Light neutral gray
- **Cards:** White with subtle shadow

## 8.3 Typography

- Heading: Inter / system sans
- Large numbers for financial summaries
- Small muted labels for metadata

## 8.4 Components

- App shell with sidebar + topbar
- Summary cards
- Data tables
- Modal form for add/edit transaction
- Charts
- Progress bars
- Tabs
- Toast notifications
- Empty states

## 9\. Sample Screenshots / Wireframes

These are low-fidelity layout references for implementation.

## 9.1 Login Screen

+--------------------------------------------------+

| Personal Finance Tracker                               |
| ------------------------------------------------------ |
| Welcome back                                           |
| Email: \[\_**\_**\_**\_**\_**\_**\_**\_**\_**\_**\]    |
| Password: \[\_**\_**\_**\_**\_**\_**\_**\_**\_**\_**\] |
| \[ Log In \]                                           |
|                                                        |
| Forgot password?                                       |
| Don't have an account? Sign up                         |

+--------------------------------------------------+

## 9.2 Dashboard Screen

+--------------------------------------------------------------------------------+  
| Logo | Dashboard | Transactions | Budgets | Goals | Reports | Search | Profile |  
|--------------------------------------------------------------------------------|

| \[Balance Card\] \[Income Card\] \[Expense Card\] \[Savings Goal Card\]          |
| -------------------------------------------------------------------------------- | ----------------------- |
| Spending by Category                                                             | Income vs Expense Trend |
| \[Pie/Donut Chart\]                                                              | \[Line/Bar Chart\]      |
| -------------------------------------------------------------------------------- |
| Recent Transactions                                                              | Upcoming Bills          |
| - Grocery -\$42                                                                  | - Netflix Mar 20        |
| - Salary +\$2400                                                                 | - Rent Mar 25           |
| - Fuel -\$18                                                                     | - Spotify Mar 27        |

+--------------------------------------------------------------------------------+

## 9.3 Transactions List

+--------------------------------------------------------------------------------+

| Transactions \[Add Transaction\]                                                 |
| -------------------------------------------------------------------------------- | ------------ | --------- | ----------- | ------- | -------- |
| Filters: \[Date\] \[Type\] \[Category\] \[Account\] \[Search\_\_**\_**\_\_\_\]   |
| -------------------------------------------------------------------------------- |
| Date                                                                             | Merchant     | Category  | Account     | Type    | Amount   |
| 2026-03-01                                                                       | Grocery Mart | Food      | HDFC Bank   | Expense | -42.00   |
| 2026-03-01                                                                       | Employer Inc | Salary    | HDFC Bank   | Income  | +2400.00 |
| 2026-03-02                                                                       | Uber         | Transport | Credit Card | Expense | -11.50   |

+--------------------------------------------------------------------------------+

## 9.4 Add Transaction Modal

+--------------------------------------------+

| Add Transaction |
| --------------- |

| Type: (o) Expense ( ) Income ( ) Transfer  
| Amount: \[\_**\_**\_**\_**\_**\_**\__\] |  
| Date: \[\_\*\*\_/_\_**/\_**\_**\_\_\] |  
| Account: \[Select v\] |  
| Category: \[Select v\] |  
| Merchant: \[\_**\_**\_**\_**\_**\_**\_\_\] |  
| Note: \[\_**\_**\_**\_**\_**\_**\_\_\] |  
| Tags: \[\_**\_**\_**\_**\_**\_\*\*\_\_\] |  
| |  
| \[Cancel\] \[Save\] |  
+--------------------------------------------+

## 9.5 Budgets Screen

+----------------------------------------------------------------------------+

| Budgets \[Set Budget\]                        |
| --------------------------------------------- |
| Food 650 / 800 \[########----\] 81%           |
| Transport 120 / 250 \[#####-------\] 48%      |
| Entertainment 210 / 200 \[###########-\] 105% |
| Shopping 75 / 300 \[###---------\] 25%        |

+----------------------------------------------------------------------------+

## 9.6 Goals Screen

+----------------------------------------------------------------------------+

| Savings Goals \[Add Goal\]                                         |
| ------------------------------------------------------------------ |
| Emergency Fund 45,000 / 100,000 \[######------\] 45% Due: Dec 2026 |
| Vacation 20,000 / 50,000 \[####--------\] 40% Due: Aug 2026        |

+----------------------------------------------------------------------------+

## 9.7 Reports Screen

+----------------------------------------------------------------------------+

| Reports                                                                      |
| ---------------------------------------------------------------------------- |
| Date Range: \[This Month v\] Account: \[All v\] Type: \[All v\]              |
| ---------------------------------------------------------------------------- |
| \[Bar Chart: Category Spend\]                                                |
| ---------------------------------------------------------------------------- |
| \[Line Chart: Income vs Expense by Month\]                                   |
| ---------------------------------------------------------------------------- |
| Top Categories: Food, Rent, Transport                                        |

+----------------------------------------------------------------------------+

## 10\. Detailed UI Flows

## 10.1 Onboarding Flow

- User lands on marketing/login page.
- User clicks **Sign Up**.
- User enters email, password, name.
- System validates input.
- Account is created.
- User is redirected to optional onboarding.
- User creates first account (e.g. Bank Account).
- User optionally sets first monthly budget.
- User lands on dashboard.

## 10.2 Add Expense Flow

- User clicks **Add Transaction**.
- Modal opens with default type = Expense.
- User enters amount, date, account, category, merchant.
- User clicks **Save**.
- Frontend validates required fields.
- API stores transaction.
- Account balance and dashboard widgets refresh.
- Toast shown: "Transaction saved."

## 10.3 Create Budget Flow

- User navigates to Budgets.
- User clicks **Set Budget**.
- User chooses category, month, amount.
- User saves budget.
- Budget appears in list with progress bar.
- Dashboard reflects updated budget summary.

## 10.4 Goal Contribution Flow

- User opens Goals.
- User selects an existing goal.
- User clicks **Add Contribution**.
- User enters amount and source account.
- API creates transaction and updates goal balance.
- Progress bar and account balance refresh.

## 10.5 Recurring Bill Flow

- User opens Recurring.
- User clicks **New Recurring Item**.
- User enters title, amount, category, account, frequency.
- User saves recurring item.
- Scheduler sets nextRunDate.
- Dashboard upcoming bills widget shows new item.

## 10.6 Reporting Flow

- User opens Reports.
- User selects date range and filters.
- Frontend requests aggregated data from API.
- Charts and tables update.
- User optionally exports CSV.

## 11\. API Specification

## 11.1 Auth

- POST /api/auth/register
- POST /api/auth/login
- POST /api/auth/refresh
- POST /api/auth/forgot-password
- POST /api/auth/reset-password

## 11.2 Transactions

- GET /api/transactions
- POST /api/transactions
- GET /api/transactions/{id}
- PUT /api/transactions/{id}
- DELETE /api/transactions/{id}

### Sample Create Transaction Request

{  
"type": "expense",  
"amount": 42.50,  
"date": "2026-03-13",  
"accountId": "uuid",  
"categoryId": "uuid",  
"merchant": "Grocery Mart",  
"note": "Weekly groceries",  
"tags": \["family", "weekly"\]  
}

## 11.3 Categories

- GET /api/categories
- POST /api/categories
- PUT /api/categories/{id}
- DELETE /api/categories/{id}

## 11.4 Accounts

- GET /api/accounts
- POST /api/accounts
- PUT /api/accounts/{id}
- POST /api/accounts/transfer

## 11.5 Budgets

- GET /api/budgets?month=3&year=2026
- POST /api/budgets
- PUT /api/budgets/{id}
- DELETE /api/budgets/{id}

## 11.6 Goals

- GET /api/goals
- POST /api/goals
- PUT /api/goals/{id}
- POST /api/goals/{id}/contribute
- POST /api/goals/{id}/withdraw

## 11.7 Reports

- GET /api/reports/category-spend
- GET /api/reports/income-vs-expense
- GET /api/reports/account-balance-trend

## 11.8 Recurring

- GET /api/recurring
- POST /api/recurring
- PUT /api/recurring/{id}
- DELETE /api/recurring/{id}

## 12\. PostgreSQL Schema

## 12.1 Users

create table users (  
id uuid primary key,  
email varchar(255) unique not null,  
password_hash text not null,  
display_name varchar(120),  
created_at timestamp not null default now()  
);

## 12.2 Accounts

create table accounts (  
id uuid primary key,  
user_id uuid not null references users(id),  
name varchar(100) not null,  
type varchar(30) not null,  
opening_balance numeric(12,2) not null default 0,  
current_balance numeric(12,2) not null default 0,  
institution_name varchar(120),  
created_at timestamp not null default now()  
);

## 12.3 Categories

create table categories (  
id uuid primary key,  
user_id uuid references users(id),  
name varchar(100) not null,  
type varchar(20) not null,  
color varchar(20),  
icon varchar(50),  
is_archived boolean not null default false  
);

## 12.4 Transactions

create table transactions (  
id uuid primary key,  
user_id uuid not null references users(id),  
account_id uuid not null references accounts(id),  
category_id uuid references categories(id),  
type varchar(20) not null,  
amount numeric(12,2) not null,  
transaction_date date not null,  
merchant varchar(200),  
note text,  
payment_method varchar(50),  
created_at timestamp not null default now(),  
updated_at timestamp not null default now()  
);

## 12.5 Budgets

create table budgets (  
id uuid primary key,  
user_id uuid not null references users(id),  
category_id uuid not null references categories(id),  
month int not null,  
year int not null,  
amount numeric(12,2) not null,  
alert_threshold_percent int default 80  
);

## 12.6 Goals

create table goals (  
id uuid primary key,  
user_id uuid not null references users(id),  
name varchar(120) not null,  
target_amount numeric(12,2) not null,  
current_amount numeric(12,2) not null default 0,  
target_date date,  
status varchar(30) not null default 'active'  
);

## 12.7 Recurring Transactions

create table recurring_transactions (  
id uuid primary key,  
user_id uuid not null references users(id),  
title varchar(120) not null,  
type varchar(20) not null,  
amount numeric(12,2) not null,  
category_id uuid references categories(id),  
account_id uuid references accounts(id),  
frequency varchar(20) not null,  
start_date date not null,  
end_date date,  
next_run_date date not null,  
auto_create_transaction boolean not null default true  
);

## 13\. Backend Architecture

### Layers

- Controllers
- Application services
- Domain models
- Repository / EF Core layer
- PostgreSQL

### Suggested Structure

/backend  
/Controllers  
/Services  
/DTOs  
/Entities  
/Repositories  
/Migrations

### Cross-Cutting Concerns

- Logging
- Validation
- Authentication middleware
- Exception handling middleware
- Background job for recurring transaction generation

## 14\. Frontend Architecture

### Suggested React Structure

/frontend/src  
/components  
/pages  
/features  
/auth  
/transactions  
/budgets  
/goals  
/reports  
/services  
/hooks  
/store  
/types  
/utils

### Recommended Libraries

- React Router
- TanStack Query
- Zustand or Redux Toolkit
- React Hook Form
- Zod
- Recharts
- Axios

## 15\. State Management Guidelines

### Server State

Use TanStack Query for: - transactions - budgets - dashboard summary - goals - reports

### Local UI State

Use Zustand or component state for: - modal open/close - active filters - selected date range - table sorting

## 16\. Validation Rules

### Transaction Rules

- Amount required and greater than 0
- Date required
- Account required
- Category required except transfer
- Transfer requires source and destination account

### Budget Rules

- One budget per category per month per user
- Amount must be > 0

### Goal Rules

- Target amount must be > 0
- Contribution cannot exceed available balance if linked to account

## 17\. Notifications and Alerts

### Examples

- Budget 80% used
- Budget exceeded
- Upcoming recurring payment in 3 days
- Goal reached
- Transaction saved successfully

### Notification Channels in V1

- In-app toast
- In-app alert banners

## 18\. Error States and Empty States

### Empty States

- No transactions yet → show CTA to add first transaction
- No budgets yet → suggest budget creation
- No goals yet → suggest goal setup
- No report data → suggest expanding date range

### Error States

- API unavailable
- Unauthorized session expired
- Validation error on form submit
- Failed chart/report fetch

## 19\. Security and Permissions

### Access Model

Single-user ownership of all records. All queries must be scoped by userId on backend.

### Security Controls

- JWT access tokens
- refresh tokens
- hashed passwords
- HTTPS only
- audit logs for key money-impacting actions (recommended)

## 20\. Analytics / Telemetry

### Product Events

- signup_completed
- first_transaction_added
- budget_created
- goal_created
- recurring_created
- report_exported

## 21\. Milestones

### Milestone 1

- Auth
- Accounts
- Transactions CRUD
- Basic dashboard

### Milestone 2

- Categories
- Budgets
- Reports basics

### Milestone 3

- Goals
- Recurring transactions
- Export
- Polish and responsive design

## 22\. Acceptance Criteria Summary

### Dashboard

- Shows month summary cards
- Shows recent transactions
- Shows category spending chart

### Transactions

- User can add/edit/delete transactions
- Filters work correctly
- Balances update after changes

### Budgets

- User can define monthly budgets
- Progress reflects actual spend
- Over-budget states are visible

### Goals

- User can create and contribute to goals
- Progress percentage updates correctly

### Reports

- Date filters update charts and summary data
- Export returns correct filtered dataset

## 23\. Future Enhancements

- Bank sync
- Receipt scanning
- AI categorization suggestions
- Shared household budgets
- Mobile app
- Push notifications
- Multi-currency support

## 24\. Build Order Recommendation

- Auth + app shell

- Accounts + categories

- Transactions CRUD

- Dashboard summary

- Budgets

- Goals

- Recurring transactions

- Reports + exports

- Responsive polish

- Tests + deployment