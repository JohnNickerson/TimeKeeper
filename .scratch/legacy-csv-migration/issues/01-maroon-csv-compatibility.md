# 01: Verify Maroon CSV compatibility and upgrade package references

**What to build:** TimeKeeper uses the first released Maroon package that supports the agreed time CSV header and `MergeRevision` column, while preserving the ability to read and write existing headerless time rows. All TimeKeeper projects use the same compatible package release.

**Blocked by:** None (can start immediately)

**Status:** needs-info

- [x] Test the current Maroon package against headerless 11-column time rows and confirm whether reading still works.
- [ ] Test the current Maroon package against new headered time rows containing `MergeRevision` and confirm whether writing and reading preserve that field.
- [x] Upgrade every TimeKeeper Maroon package reference to the verified compatible released package version.
- [x] Confirm all four package references remain aligned and the solution builds.
- [ ] If the package does not satisfy the compatibility contract, document the precise missing behavior and leave TimeKeeper blocked on the required Maroon follow-up rather than silently using unsupported behavior.

## Comments

Verification found that Maroon `0.5.6` is the latest package available from the configured Maroon feeds and is already the package version used by all four projects. Its `TimeLogCsvSource` successfully reads 11-column headerless rows and 12-column rows with the agreed header; it also reads and writes `MergeRevision` through the public CSV source seam.

The remaining upstream gap is that inserting a row into an empty time CSV writes data without the required `StartTime,...,MergeRevision` header. Maroon needs a follow-up release that emits the header while retaining legacy 11-column read compatibility and `MergeRevision` round-trip behavior.
