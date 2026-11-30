Status: PASS

Date: 2026-12-01 (Asia/Dhaka)

## Scope and files changed/deleted

Confirmed `git branch --show-current` returned `roy` before reading or changing task files; `git status --short` was empty before implementation. Worked only in this backend repository. No staging, commits, pushes, browser testing, API calls, database access, migrations, or production actions.

- Added `src/CleanArchitecture/Application/Common/Mappings/UserMappings.cs`: explicit `User.ToProfileResponse()` extension.
- Modified `src/CleanArchitecture/Application/Services/AuthService.cs`: removed the mapper dependency, constructor parameter, field and import; replaced both calls in `GetProfile()` and `UpdateProfilePicture()`.
- Deleted `src/CleanArchitecture/Application/Common/Mappings/MapProfile.cs`, including the unused sign-in and reverse mappings. Kept the mappings directory and its existing helper.
- Modified `src/CleanArchitecture/Web/ConfigureServices.cs`: removed mapper registration; retained `System.Reflection` for validator registration.
- Modified `Directory.Packages.props`: removed both mapper package versions and updated the validation-library comment.
- Modified `src/CleanArchitecture/CleanArchitecture.csproj`: removed both mapper package references.
- Added this report: `docs/tracking/reports/BATCH-C-backend-codex.md`.

## Mapper

Explicitly copies all 13 fields: `Id`, `Name`, `Email`, `Phone`, `Role`, `Address`, `AvatarUrl`, `IsActive`, `Permissions`, `ReceiveEmailNotifications`, `LastLoginAt`, `CreatedAt`, `UpdatedAt`.

`Address`, `AvatarUrl`, and `Permissions` retain `?? string.Empty`. `City` remains the existing computed getter from `Address`. The response model is unchanged, including `[JsonPropertyName("avatarURL")]`; no password hash, refresh token, audit-user IDs or deletion flag is exposed.

## Leftover mentions

Searched the whole non-ignored repository, including `src/`, for `AutoMapper`, `IMapper`, `Profile`, and `CreateMap`. There are no mapper-library imports, types, registrations, mappings or package references left in application source/configuration. No test projects exist in the solution. Restored application/shared asset graphs and the built application dependency manifest also contain no AutoMapper reference.

Unrelated profile endpoint/type names remain in `UserMappings.cs`, `UserProfileResponse.cs`, `IAuthService.cs`, `UpdateProfilePictureRequest.cs`, `AuthService.cs`, `UpdateProfilePictureRequestValidation.cs`, and `AuthController.cs`. The standalone word `Profile` remains in the Swagger description at `src/CleanArchitecture/Web/Controller/AuthController.cs:114`. `postman/Ardh_Postman_Collection.json` retains profile request/example labels and profile-image comments. These are endpoint terminology, not mapping-library usage.

Markdown matches retained:

- `README.md`: profile endpoint documentation.
- `docs/tracking/STATUS.md`: Batch C and historical advisory notes.
- `docs/tracking/prompts/BATCH-C-backend.md`: the task specification.
- `docs/tracking/reports/BATCH-2-backend-codex.md`.
- `docs/tracking/reports/BATCH-2-backend-review.md`.
- `docs/tracking/reports/BATCH-3-backend-codex.md`.
- `docs/tracking/reports/BATCH-3-backend-review.md`.
- `docs/tracking/reports/BATCH-4-backend-codex.md`.
- `docs/tracking/reports/BATCH-B-backend-codex.md`.
- This report.

The throw-away comparison and old mapper/library copies remain only under ignored `obj/batch-c-check/`, outside the solution and application source. No test project or package dependency was added to tracked repository files.

## Build warnings before/after

Used .NET SDK 8.0.422. Ran `dotnet restore` followed by `dotnet build --no-restore -t:Rebuild` both before and after the change. Rebuild ensures warning counts include compilation of both projects.

| Check | Before | After |
| --- | --- | --- |
| Restore | PASS; 3 AutoMapper NU1903 warnings | PASS; no warnings |
| Full rebuild | PASS; 0 errors, 31 warnings | PASS; 0 errors, 28 warnings |
| AutoMapper NU1903 warnings in build | 3 | 0 |
| Other unique build warnings | 28 | Same 28, no new warnings |

The live NuGet audit reported three AutoMapper advisories rather than the two stated in the prompt: `GHSA-6vhm-j9h7-f9gh`, `GHSA-gpwp-5797-mjff`, and `GHSA-rvv3-g6hj-g44x`. All three disappeared. Compared unique non-AutoMapper warning lines, including file/line/code/message: no differences. Remaining warning counts: CS8618 (6), CS8625 (4), CS8603 (8), CS8602 (4), CS8601 (4), CS8600 (2).

`dotnet list package --vulnerable` completed successfully against the configured NuGet source and reported no vulnerable packages for either `CleanArchitecture` or `CleanArchitecture.Shared`. AutoMapper is absent.

`git diff --check` passed.

## Comparison result

PASS: 28/28 property comparisons and 2/2 byte-identical serialized JSON payloads. The ignored console harness uses actual AutoMapper 12.0.1 with the original, unchanged `MapProfile.cs` copied before deletion, and calls the new mapper from the rebuilt application assembly. It references existing assemblies directly, with no added NuGet packages. Serialization uses MVC web defaults and the same null handling, reference handling and converter sequence as `MvcExtension.cs`.

Both cases set every other user field, including synthetic sensitive values that must not appear in the response. The second case sets `Address`, `AvatarUrl`, `Permissions` and `LastLoginAt` to null; opposite boolean values and a different role also check that defaults are not substituted. Every response property is compared against the original mapper and its independently derived source value.

| Property | All fields set: old = new | Nullable fields null: old = new |
| --- | --- | --- |
| Id | `b45f776c-83af-4e24-b8f0-001122334455` | Same ID |
| Name | `" Sample User "` | `" Sample User "` |
| Email | `sample@example.invalid` | `sample@example.invalid` |
| Phone | `+8801000000000` | `+8801000000000` |
| Role | `viewer` | `accountant` |
| Address | `" Dhaka, Bangladesh "` | `""` |
| AvatarUrl | `/image/sample-avatar.png` | `""` |
| IsActive | `false` | `true` |
| Permissions | `dashboard,reports` | `""` |
| ReceiveEmailNotifications | `false` | `true` |
| LastLoginAt | `2026-11-30T13:14:15Z` | `null` |
| CreatedAt | `2025-02-03T04:05:06Z` | Same timestamp |
| UpdatedAt | `2026-11-29T10:11:12Z` | Same timestamp |
| City (computed) | `" Dhaka, Bangladesh "` | `""` |

Verified the complete expected JSON key set, including `avatarURL` and `city`, with no additional fields. The three null strings and computed city serialize as empty strings; null `lastLoginAt` is omitted. Existing string trimming during serialization behaves identically. Password hash, refresh token and other non-response fields remain absent. The response model was not edited.

Reproduce the comparison with `dotnet run --project obj/batch-c-check/Comparison.csproj`. Evidence logs: `obj/batch-c-check/before-restore.log`, `before-build.log`, `after-restore.log`, `after-build.log`, `comparison.log`, and `vulnerable.log`. Optional local HTTP checking was not needed; all checks ran without connecting to an API or database.

All implementation and report changes are left uncommitted on `roy`.
