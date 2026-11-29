# RowScout CSV Quality Inspector

**Author — Jerald Bradley**  
Advanced Object Oriented Programming in C# · Phase 1

RowScout is a C# console application that checks CSV files for common data quality problems before they are used in reports, analysis, or visualizations. Configurable validation profiles let users apply different checks to different datasets, such as service requests, location records, or business exports.

## Features

- Detect missing required values and duplicate identifiers.
- Check numeric values against user-defined minimum and maximum bounds.
- Create, view, rename, and delete validation profiles.
- Add, replace, and remove rules within a profile.
- Display each issue with its record number, column name, and explanation.
- Handle malformed CSV input with readable errors.

## Current Phase

Phase 1 implements the application classes and terminal workflow. Profiles are stored in memory and reset when the application closes. SQLite persistence is planned for Phase 2.

## Getting Started

Install the .NET 8 SDK and download or clone this repository. In a terminal, navigate to the folder containing `RowScout.csproj`, then run:

```bash
dotnet run
```

The app starts with a sample profile named **Sample location checks**, ID `1`. Use the terminal menu to manage profiles or scan a CSV file.

## Try the Demo

The `Samples` folder contains fictional CSV files for demonstrating validation behavior.

| File | Expected result with the initial sample profile |
| --- | --- |
| `Samples/locations.csv` | 3 records scanned and 4 issues found |
| `Samples/clean.csv` | 2 records scanned and 0 issues found |
| `Samples/malformed.csv` | A field-count error followed by a return to the menu |

To run the first scan, choose **5**, enter profile ID **1**, and enter `Samples/locations.csv` as the file path.

The four issues are a blank ID, a duplicate ID, an out-of-range latitude, and a nonnumeric latitude. To demonstrate editing, replace the latitude rule with a range of `-180` to `180` and scan again. The issue count drops to three because `95` falls within the new bounds.

## Validation Behavior

| Rule | Behavior |
| --- | --- |
| `RequiredFieldRule` | Flags empty or whitespace-only values |
| `UniqueValueRule` | Flags repeated values after their first occurrence using trimmed, case-sensitive comparison |
| `NumericRangeRule` | Flags nonnumeric values and numbers outside inclusive minimum and maximum bounds |

Unique and numeric rules skip blank values. Add a required-field rule when a column must contain a value.

CSV headers are trimmed and matched case-sensitively. The parser supports quoted commas, escaped quotation marks, and multiline fields. Blank physical lines are ignored, and logical data records are numbered from 1 after the header.

Empty files, invalid headers, missing configured columns, malformed quoting, and inconsistent field counts stop the scan with an error. A header-only file reports zero data records. RowScout reports issues for the user to correct in the source file.

## Object-Oriented Design

| Concept | Implementation |
| --- | --- |
| Abstraction | `ValidationRule` defines the shared rule contract |
| Inheritance | The three rule classes inherit from `ValidationRule` |
| Polymorphism | `CsvScanner` calls each rule's overridden `Evaluate()` method through the base type |
| Composition | `ValidationProfile` owns a private collection of validation rules |
| Encapsulation | Private fields, get-only properties, and controlled methods protect object state |
| Interface | `IProfileRepository` defines the profile storage operations |
| Constructors | Classes initialize their required data through constructors |

`ReplaceRuleAt()` replaces an existing rule while preserving its position. `InMemoryProfileRepository` implements the storage interface for Phase 1. The planned SQLite repository will use the same interface.

## Verification

The Phase 1 application was built using .NET SDK 8.0.408 with zero warnings and zero errors. Terminal checks covered scanning, malformed CSV recovery, rule replacement, profile creation, rename, and deletion. Additional checks covered empty files, duplicate headers, missing columns, malformed quotes, multiline values, header-only files, and escaped quotes.

## Planned Development

Phase 2 will add SQLite storage so profiles and their rules remain available between application sessions. The final project will include the completed application and documentation mapping its design and implementation to the course requirements.
