# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Fixed

- Year-over-year dashboard charts now space years consistently, including when the current year is incomplete.

## [0.6.0.0] - 2026-12-31

### Added

- In Account Management, choose Close account from the Actions menu to close an account and keep its balance history. The closing month must be after the opening month and the last recorded balance, and no later than the current month. If you can't close the account yet, the dialog shows when you can.

### Changed

- Add New Account now creates open accounts only. To record an account that has already closed, add it first, then set its closing month in Account Management.
- On Windows, NetWorthTracker now opens maximised every time you launch it.

## [0.5.0.0] - 2026-12-30

### Changed

- In Account Management, Active now includes all accounts without a closing date, even those that open in the future. Closed includes all accounts with a closing date, even if that date is in the future.
- Add Balance shows the account name and selected month as plain text. Only the balance amount is editable. To record a balance for another month, select it in Monthly Check-in.
- Copy balance from last month is now easier to click below the amount field and copies the balance from the month before the selected month.

### Fixed

- Fixed an issue where switching months quickly in Monthly Check-in could show accounts and balances for the previous selection.
- Monthly Check-in now updates net worth and its monthly change as soon as you save a balance.
- Fixed a rare issue where dashboard trends could use different months if the date changed while the screen was opening.

## [0.4.0.0] - 2026-12-28

### Added

- Added a Settings screen with live previews for Warm Paper, Ember Ledger, Sage Ledger, and Pine Shadow. Warm Paper is the default, and the app remembers your choice on the device.

### Changed

- Renamed Accounts to Account Management in the navigation and page header.
- The Closed and All tabs now show a Closed Date column in place of account status labels. The Active tab omits the column.
- Closed account names use standard text in Account Management and Monthly Check-in.

## [0.3.2.0] - 2026-12-16

### Fixed

- Fixed net-worth change cards showing increases and decreases in the wrong direction.

## [0.3.1.0] - 2026-12-16

### Changed

- The Net Worth chart now uses straight lines instead of curves and is labeled "Net Worth".

### Fixed

- Dashboard summaries now show when monthly data is missing instead of treating it as a zero balance.
- Net-worth change cards and trend charts now show absolute changes when net worth crosses zero; percentage changes may be unavailable.
- Missing months or years now appear as gaps in trend charts, and changes after a gap are unavailable instead of being compared with an earlier period.
- Percentage-change trend charts now cap bars at ±100% for readability and mark zero or unavailable changes.

## [0.3.0.0] - 2026-11-28

### Changed

- The Accounts page now shows account status for the current month and no longer displays the dashboard's month selector or summary cards.

### Fixed

- Account creation now explains when the closing month is not after the opening month.
- Adding a monthly balance now shows an error when the account is inactive or a balance already exists for that month.
- Improved the precision of large values in net worth trend charts.

## [0.2.0.0] - 2026-11-25

### Changed

- Seperated monthly checkin into its own tab.

## [0.1.2.0] - 2026-11-24

### Fixed

- Adding an account with a duplicate name shows an error message.

## [0.1.1.0] - 2026-10-28

### Fixed
- Syncfusion license key error shows on all pages.

### Changed
- Updated `actions/cache` GitHub Actions dependency from v4 to v6 across CI workflows.
- Updated Rider IDE project settings.

## [0.1.0.0] - 2026-10-27

### Added
- **Net Worth Dashboard:** Real-time calculation and overview of total net worth, total assets, and total liabilities.
- **Account Management:** Create, edit, and organize accounts across various asset and liability categories (cash, savings, investments, crypto, loans, and credit cards).
- **Monthly Balance History:** Track monthly balance records per account with streamlined entry, editing, and historical review.
- **Interactive Visualizations & Analytics:**
  - Historical net worth growth trends over time.
  - Monthly change comparisons and breakdown charts.
  - Asset allocation and portfolio distribution views.
- **Offline & Private Data Storage:** Local-first SQLite database keeping all financial data privately stored on your device.
- **Modern Desktop Experience:** Native Windows application with dark mode support and responsive UI.
