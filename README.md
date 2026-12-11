# Ambulanta – Napredne .NET tehnologije, tema 13: automatsko beleženje izmena (audit log)

Evidencija pacijenata u ambulanti (Pacijent, Pregled, Lekar, Lek, Terapija) kao ASP.NET Core Web API,
plus eksperiment koji poredi **ručni audit u handlerima** (početno stanje) sa **SaveChanges interceptorom** (poboljšanje).

## Preduslovi

- .NET 10 SDK
- SQL Server LocalDB (dolazi uz Visual Studio) – ili SQL Server Express/Developer, pa u
  `src/Ambulanta.Api/appsettings.json` promeni `ConnectionStrings:Default`
  (npr. `Server=localhost\\SQLEXPRESS;Database=AmbulantaDb;Trusted_Connection=True;TrustServerCertificate=True`)
- PowerShell (za skripte), SSMS (opciono, za pregled tabele `AuditLog`)

## Prvo pokretanje

```powershell
.\scripts\setup.ps1
```

Skripta instalira `dotnet-ef`, builduje rešenje, pravi inicijalnu migraciju u
`src/Ambulanta.Infrastructure/Persistence/Migrations` i kreira bazu. Migracija se pravi kod tebe (Code First),
pa je commit-uj u git.

Ručno, ako ne koristiš skriptu:

```powershell
dotnet tool install --global dotnet-ef
dotnet ef migrations add Inicijalna -p src/Ambulanta.Infrastructure -s src/Ambulanta.Api -o Persistence/Migrations
dotnet ef database update -p src/Ambulanta.Infrastructure -s src/Ambulanta.Api
```

Pokretanje API-ja (pri startu se primenjuju migracije i ubacuju početni podaci):

```powershell
dotnet run --project src/Ambulanta.Api --launch-profile "Interceptor (posle)"
dotnet run --project src/Ambulanta.Api --launch-profile "Manual (pre)"
```

Swagger: http://localhost:5080/swagger (dugme **Authorize** → nalepi token iz `/api/auth/login`).
Za brzo ručno testiranje: `src/Ambulanta.Api/Ambulanta.Api.http`.

### Korisnici (samo za lokalni razvoj)

| Email | Lozinka | Uloga |
|---|---|---|
| admin@ambulanta.local | Admin123! | Admin (vidi audit log, reset baze) |
| petar.petrovic@ambulanta.local | Lekar123! | Lekar |
| jelena.jovanovic@ambulanta.local | Lekar123! | Lekar (u eksperimentu: „drugi korisnik“) |
| marija.markovic@ambulanta.local | Sestra123! | Sestra |

JWT ključ je u `appsettings.Development.json` samo za lokalni rad. Van toga koristi user-secrets:
`dotnet user-secrets set "Jwt:Key" "<dugačak-tajni-ključ>" --project src/Ambulanta.Api`.

## Eksperiment (tema 13)

```powershell
.\scripts\eksperiment.ps1
```

Skripta za svaki režim (`Manual`, pa `Interceptor`) podigne API, pusti istih **10 operacija** tri puta
(baza se pre svakog ponavljanja vraća u početno stanje) i ugasi API. Rezultati se upisuju u
`rezultati/rezultati_<režim>_<vreme>.md` i `.csv`: koliko operacija je ostavilo trag, da li je trag
ispravnog oblika i šta mu nedostaje, vreme po operaciji i dodatna provera za `ExecuteUpdate`.

Ručno (dva terminala):

```powershell
dotnet run --project src/Ambulanta.Api --launch-profile "Manual (pre)"
dotnet run --project tools/Ambulanta.Experiment -- http://localhost:5080 --ponavljanja=3
```

Detalji (scenario, pravila ocenjivanja, odgovori na pitanja i plan prezentacije) su u [docs/TEMA13.md](docs/TEMA13.md).

## Arhitektura

```
src/
  Ambulanta.Domain          entiteti, IAuditable, [AuditMask], [AuditIgnore]
  Ambulanta.Application     Features/<celina>/Commands i Queries (CQRS, MediatR), DTO-ovi,
                            FluentValidation, interfejsi (UoW, repozitorijumi)
  Ambulanta.Infrastructure  EF Core (DbContext, konfiguracije, migracije), repozitorijumi, UoW,
                            Identity, AuditInterceptor, ručni audit, seed
  Ambulanta.Api             kontroleri, JWT, obrada grešaka (ProblemDetails), Swagger
tools/
  Ambulanta.Experiment      konzolna aplikacija za eksperiment
scripts/                    setup.ps1, eksperiment.ps1
docs/                       TEMA13.md
```

Tok jednog zahteva (npr. `PUT /api/pacijenti/{id}`):

```
PacijentiController.Update
  → MediatR ISender.Send(UpdatePacijentCommand)
    → ValidationBehavior (FluentValidation)            400 ako nije ispravno
      → UpdatePacijentCommandHandler
          → IUnitOfWork.Pacijenti.GetByIdAsync          404 ako ne postoji
          → menja svojstva (EF ChangeTracker beleži izmene)
          → IUnitOfWork.SaveChangesAsync
              → AuditInterceptor.SavingChangesAsync      ← ovde radi tema 13
                  čita ChangeTracker, dodaje red u AuditLog
              → jedan SaveChanges = jedna transakcija (izmena + audit)
  ← 204 No Content
```

## Zahtevi predmeta → gde su u kodu

| Zahtev | Gde |
|---|---|
| EF Core Code First, migracije | `Infrastructure/Persistence/AppDbContext.cs`, `Configurations/Konfiguracije.cs`, `Persistence/Migrations` (pravi `setup.ps1`) |
| Veza 1:N | Pacijent → Pregledi, Lekar → Pregledi (`PregledConfiguration`) |
| Veza M:N sa dodatnim podatkom | Pregled ↔ Lek preko `Terapija` (Doza, DnevnoPuta, TrajanjeDana, Napomena), kompozitni ključ |
| DTO-ovi | `Application/Features/*/…Dtos.cs` |
| Statusni kodovi | 200, 201 (CreatedAtAction), 204, 400, 401, 403, 404, 409 – `GlobalExceptionHandler.cs` |
| FluentValidation | validatori uz svaki Command; `ValidationBehavior` u MediatR pipeline-u |
| Unit of Work + Repository | `Application/Common/Interfaces/Interfejsi.cs`, `Infrastructure/Repositories/Repozitorijumi.cs` |
| CQRS + MediatR | `Application/Features/<celina>/Commands` i `/Queries`: fajl po use case-u (poruka + validator + handler) |
| Identity + JWT | `Infrastructure/Identity`, `Services/Servisi.cs` (AuthService), `Api/Services/ApiServisi.cs` (JwtTokenService), `Program.cs` |
| Autorizacija po ulogama | `[Authorize(Roles = …)]` u kontrolerima; audit log samo Admin |
| **Tema 13** | `Infrastructure/Audit/AuditInterceptor.cs`, `Audit/RucniAudit.cs`, `DependencyInjection.cs` (prekidač `Audit:Mode`), `tools/Ambulanta.Experiment` |

## Prekidač `Audit:Mode`

- `Manual` – početno stanje: handleri sami pozivaju `IManualAuditService`, svaki na svoj način, a neki ga zaborave.
- `Interceptor` – poboljšanje: ručni audit je zamenjen praznom implementacijom (`NoOpManualAuditService`), a sve beleži `AuditInterceptor`.

Isti kod služi za oba merenja, pa su uslovi isti. Ručni pozivi su ostavljeni u handlerima samo zbog
ponovljivosti eksperimenta; u konačnoj verziji se brišu zajedno sa `IManualAuditService`.
