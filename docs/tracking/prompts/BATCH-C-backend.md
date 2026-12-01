# Codex task — Batch C, BACKEND (remove AutoMapper)

Repo: `C:\Users\ROY\Desktop\works\ARDH-Backend`, branch **`roy`**. AutoMapper 12.0.1 carries two high-severity NuGet advisories (NU1903). The app uses it for exactly **one** mapping (`User` → `UserProfileResponse`, 2 call sites), so remove the package and map by hand. No behaviour change: the JSON of the profile endpoints must stay **identical**.

## Current usage (verified)
- `Directory.Packages.props` lines 21–22: `AutoMapper`, `AutoMapper.Extensions.Microsoft.DependencyInjection` (12.0.1).
- `src/CleanArchitecture/CleanArchitecture.csproj` lines 23–24: the two `PackageReference`s.
- `src/CleanArchitecture/Web/ConfigureServices.cs:21`: `services.AddAutoMapper(Assembly.GetExecutingAssembly());`
- `src/CleanArchitecture/Application/Common/Mappings/MapProfile.cs`: `CreateMap<User, UserSignInResponse>().ReverseMap()` (**unused**) and `CreateMap<User, UserProfileResponse>()` with `Address`, `AvatarUrl`, `Permissions` mapped as `src.X ?? string.Empty`.
- `src/CleanArchitecture/Application/Services/AuthService.cs`: `IMapper` injected; `_mapper.Map<UserProfileResponse>(user)` in `GetProfile()` (~line 138) and `UpdateProfilePicture()` (~line 184).

## Change
1. Add a small hand-written mapper, e.g. `Application/Common/Mappings/UserMappings.cs` with `public static UserProfileResponse ToProfileResponse(this User user)`. Copy **every** property that AutoMapper fills today: `Id, Name, Email, Phone, Role, Address, AvatarUrl, IsActive, Permissions, ReceiveEmailNotifications, LastLoginAt, CreatedAt, UpdatedAt` — with `Address`, `AvatarUrl`, `Permissions` as `?? string.Empty` (same as the profile). `City` is computed from `Address`; do not set it. Do **not** copy `PasswordHash`, `RefreshToken` or any other field (the response has no such properties — keep it that way).
2. `AuthService`: remove the `IMapper` constructor parameter, field and `using AutoMapper;`; use `user.ToProfileResponse()` at both call sites.
3. Delete `MapProfile.cs` (and the `Mappings` folder only if it ends up empty — it won't if you put `UserMappings.cs` there).
4. Remove the `AddAutoMapper(...)` line; remove `using System.Reflection;` only if nothing else in that file uses it (it is used by the validators line — keep it then).
5. Remove both AutoMapper `PackageVersion` lines and both `PackageReference` lines.
6. Search the whole repo (`src/`, tests if any) for `AutoMapper`, `IMapper`, `Profile`, `CreateMap` and make sure nothing is left (docs/markdown mentions may stay; list them in the report).

## Checks
- `dotnet restore` + `dotnet build`: 0 errors; the two **NU1903 AutoMapper** warnings are gone; no new warnings.
- `dotnet list package --vulnerable` (if available): AutoMapper no longer listed.
- Field-by-field comparison: for a `User` with all fields set **and** one with `Address`/`AvatarUrl`/`Permissions` null, show that the new mapper produces the same values AutoMapper produced before (a throw-away check outside the repo or in ignored `obj/` is fine — do not add test projects or packages to the repo). JSON property names unchanged (`avatarURL` attribute stays on the model).
- Optional: local API check of `GET` profile against `http://localhost:5240` with the local DB only — **never production**.

## Hard rules
- Confirm branch `roy` and a clean tree before starting. **Do not commit and do not push — leave all changes uncommitted.** Do not touch `main`. No browser testing. No database or migration changes.

## Report
Write `docs/tracking/reports/BATCH-C-backend-codex.md` (not committed): Status · Files changed/deleted · Mapper (field list) · Leftover mentions · Build warnings before/after · Comparison result.
Then reply in chat with just the Status line and the report path.
