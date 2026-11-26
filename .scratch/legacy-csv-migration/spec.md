# Legacy CSV Migration and Revision Metadata

Status: ready-for-agent

## Summary

When TimeKeeper starts with an existing data folder, it must migrate the original unsuffixed CSV files into the current machine's per-machine shards. It must also upgrade work-pattern shards to persist revision metadata. The migration is automatic, shared by WPF and CLI, retry-safe, and preserves the original files.

The time CSV format change is owned by Maroon and is already being delivered there. TimeKeeper must update to the first released Maroon package version containing that change; the exact version is not yet known.

## Current behavior and problems

- Startup discovers per-machine files such as `time-*.csv`, `holidays-*.csv`, and `workPatterns-*.csv`. The old unsuffixed files are not included, so existing data is not loaded into the new repositories.
- The current holiday mapper expects the revision columns and fails on the original five-column rows.
- Work-pattern CSVs persist `ID` but not revision metadata. Reading an old row creates a new in-memory revision ID each time, so that ID is not stable across restarts.
- The current Maroon time CSV has 11 headerless columns and omits `MergeRevision`. The upcoming Maroon release will add a header and `MergeRevision`, while retaining compatibility with existing headerless rows.

## CSV schemas

### Legacy time file: `time.csv`

Columns:

`Start,End,Client,Ticket,Notes,Chargeable,ID,Rev,Hash`

Mapping:

| Legacy column | Time-log field |
| --- | --- |
| `Start` | `StartTime` |
| `End` | `EndTime` |
| `Client` | `Client` |
| `Ticket` | `Project` |
| `Notes` | `Note` |
| `Chargeable` | `Billable` |
| `ID` | `ID` |
| `Rev` | `RevisionGuid` |
| `Hash` | Ignore; it is optional, unreliable duplicate-detection metadata |

Use the source file's last-write time as `LastModified`, set `IsDeleted` to `false`, and leave `PrevRevision` and `MergeRevision` empty. Preserve existing IDs and revision GUIDs; do not use the older `TkCsvImporter` for this migration.

New time files use the header and columns provided by the Maroon release:

`StartTime,EndTime,Client,Project,Note,Billable,LastModified,IsDeleted,ID,RevisionGuid,PrevRevision,MergeRevision`

The Maroon reader must detect that header explicitly and continue reading the existing 11-column headerless format.

### Legacy holiday file: `holidays.csv`

Columns:

`Date,Name,ID,Hours,WFH`

Map the values to the corresponding holiday fields, preserve `ID`, and leave previous/merge revision links empty. Generate a stable revision ID for each distinct legacy row and persist it in the new shard.

The new header is:

`Date,Name,ID,Hours,WFH,RevisionID,PrevRevisionID,MergeRevisionID`

### Legacy work-pattern file: `workpatterns.csv`

Columns:

`StartDate,EndDate,Name,SunHours,MonHours,TueHours,WedHours,ThuHours,FriHours,SatHours,SunWFH,MonWFH,TueWFH,WedWFH,ThuWFH,FriWFH,SatWFH,ID`

Preserve all existing values and `ID`. Generate and persist a stable revision ID for each distinct legacy row; leave previous/merge revision links empty.

The new header is:

`StartDate,EndDate,Name,SunHours,MonHours,TueHours,WedHours,ThuHours,FriHours,SatHours,SunWFH,MonWFH,TueWFH,WedWFH,ThuWFH,FriWFH,SatWFH,ID,RevisionID,PrevRevisionID,MergeRevisionID`

## Migration behavior

1. Implement migration in shared TimeKeeper code and invoke it before repository construction in both WPF and CLI.
2. Read the three unsuffixed legacy files when present and import their rows into the current machine's `time-[MACHINE].csv`, `holidays-[MACHINE].csv`, and `workPatterns-[MACHINE].csv` shards.
3. Keep the legacy files in place as backups. Never replace or delete them.
4. Merge with existing destination data. Do not overwrite existing records. Suppress exact duplicate rows, but retain differing records with the same entity ID as separate revisions for normal repository conflict handling.
5. Make the assigned revision identity deterministic from the source row so retries and simultaneous migrations converge. Identical source rows must resolve to the same revision; distinct differing rows with the same entity ID must remain distinct.
6. Upgrade every discovered 18-column `workPatterns-*.csv` shard, including other machines' shards, to the 21-column schema. Preserve IDs and values, assign stable revision IDs, and leave the two new link fields empty. Continue reading the old 18-column form during the transition.
7. Use a shared completion marker and an exclusive migration lock with a bounded wait. After acquiring the lock, recheck the marker. Write the marker only after all required migration work succeeds.
8. A failed or interrupted migration must be safe to retry. Do not mark completion after partial failure.
9. If a row is malformed or has invalid data, stop and report the file and row, leave all source files intact, and do not write the completion marker.
10. Upgrade all four TimeKeeper Maroon package references together to the first released version containing the agreed CSV changes.

## Concurrency and sync limitation

The default data folder is under `%OneDrive%\\Work`. A filesystem lock can coordinate local WPF/CLI processes, but it cannot guarantee a globally exclusive lock across separate OneDrive-synced machines or control sync ordering. The shared marker and lock are best-effort across devices. Deterministic revision identity and retry-safe merging must prevent logical duplication when migrations overlap. A migrated shard may take time to appear on another device while OneDrive syncs.

## Acceptance criteria

- WPF and CLI both migrate the legacy files before loading repositories.
- Legacy time rows retain their IDs and revision GUIDs and map all supported fields correctly; `Hash` is not persisted.
- Legacy holiday and work-pattern rows preserve values and IDs and receive stable, persisted revision IDs.
- Old headerless 11-column time rows and old 18-column work-pattern rows remain readable.
- Existing 18-column work-pattern shards are upgraded once, and their revision IDs remain unchanged on subsequent reads and starts.
- New and upgraded files use the specified headers and revision columns.
- Existing destination data is preserved; exact duplicates are not introduced; differing same-ID revisions remain available for conflict handling.
- Repeating migration, retrying after partial failure, or overlapping migrations does not create additional logical revisions.
- A successful migration leaves original files in place and writes the shared completion marker only after all work succeeds.
- Invalid legacy data produces an actionable error and leaves migration eligible for a later retry.
- Focused tests cover field mapping, quoted CSV values, legacy/new schema compatibility, stable revision identity, duplicate/conflict behavior, marker and lock behavior, malformed-row handling, and both startup entry points.

## Out of scope

- Persisting the legacy `Hash`/`ImportHash` field.
- Reusing or changing the old `TkCsvImporter`.
- Removing the original CSV files after migration.
- Providing a distributed lock or strong cross-device transaction guarantee over OneDrive.
