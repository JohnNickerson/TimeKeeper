
# TimeKeeper Backlog

## API
- Convert API to stateless design using actual dates.
- Parallel development of date-based methods to ease migration.
- Merge work pattern hours and WFH status tables.
- Link work patterns to clients.
- Calculate flex time per client.
- Filter reports by client.
- Support cycles longer than 7 days (e.g., 14-day or 8-day cycles).
- Calculate expected hours/WFH status using modular arithmetic.
- Support partial WFH days (percentage-based).
- Switch backend to SQLite using origin-shard pattern.
- Explore syncing without servers for mobile compatibility.
- Handle compiler warnings (nullable reference types in .NET 8).

## CLI
- Write unit tests for:
  - Work pattern editing via CLI.
  - API methods transitioning to date-based logic.
  - `set-wfh` command and edge cases (ensure correct override behaviour)
  - Work pattern prioritisation issues.
- Fix CLI configuration issues:
  - Prevent unintended file argument persistence.
  - Ensure default configuration file is written correctly.
- Add audit command for time log cleanup.
  - Check for overlaps and potential inconsistencies.
- Accept JSON input for work patterns.
- Allow individual day arguments.

## GUI
- Create, edit, and delete work patterns.
- Create, edit, and delete holidays.
- View flex time by client.
- Use TodoSort for prioritisation.

