# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added

- Add .NET 8.0 support
- Record failed calls: error status, `error.type` and an `exception` event
- Log a warning for service clients that are not traced, because they are registered after the instrumentation or as keyed service

### Changed

- Improved SQL statements for Create, Update, Delete and Retrieve operations
- Update activity creation to include SQL statements directly, improving traceability of operations.
- Upgrade dependency: OpenTelemetry 1.10.0 (but support for 1.4 upwards)
- Upgrade dependency: Microsoft.PowerPlatform.Dataverse.Client 1.2.2 (but support for 1.1.16 upwards)
- Add nullable checks to CreateConnectionLevelTags() to prevent NullReferenceException

### Deprecated

- .NET 6.0 target will be removed in future releases

### Removed

### Fixed

- Async calls are now traced until they complete, instead of until they are started
- Service clients with constructor dependencies can be resolved again
- Service clients created by the service provider are now also disposed by it
- Keyed service clients are no longer removed from the service collection
- Calls are no longer traced twice when one registration forwards to another
- The last registration still wins when a service client is registered more than once
- Choice, money and lookup columns show their value in the SQL statement, instead of a type name. A lookup also shows its table name
- Quotes in text values are escaped in the SQL statement
- Yes/no columns are written as 1 and 0 in the SQL statement, and dates in ISO 8601 format

### Security

## [1.2.0] - 2024-08-07

### Added

- Enable assembly signing so that it is a strong-named assembly

### Changed

- Upgrade dependency: OpenTelemetry 1.9.0 (but support for 1.4 upwards)
- Upgrade dependency: Microsoft.PowerPlatform.Dataverse.Client 1.1.32 (but support for 1.1.16 upwards)

## [1.1.0] - 2024-05-26

### Added

- Add SQL statement for Create, Update, Delete and Retrieve operations

## [1.0.0] - 2024-03-09

### Added

- Initial release.
