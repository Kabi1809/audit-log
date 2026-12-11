# Tema 13 – Automatsko beleženje izmena (audit log)

## 1. Problem

Propisi traže da se za svaku izmenu podataka o pacijentima zna **ko** ju je napravio, **kada** i **šta** je promenjeno.
U početnoj verziji to rade sami handleri, ručno. Posledice:

- **Zaboravljen audit.** Handler bez audit koda ne ostavlja trag (u našem kodu: brisanje pacijenta, izmena pregleda).
- **Različit oblik traga.** Svaki programer piše drugačije: jedan upisuje sve, drugi samo tekstualni opis,
  treći „INSERT“ umesto „Kreiranje“, lokalno vreme umesto UTC, bez korisnika.
- **Curenje osetljivih podataka.** Ručni zapis pri kreiranju pacijenta upisuje JMBG otvoreno.
- **Ne zna se šta je promenjeno.** Izmena bez starih i novih vrednosti kaže samo „nešto je izmenjeno“.

## 2. Rešenje: `SaveChangesInterceptor`

`Infrastructure/Audit/AuditInterceptor.cs` se uključuje jednom linijom (`options.AddInterceptors(...)`)
i radi pre **svakog** `SaveChanges`:

1. `ChangeTracker.DetectChanges()`, pa prolaz kroz sve entitete označene sa `IAuditable` u stanju Added/Modified/Deleted.
2. Za svaki pravi jedan `AuditLog` red: korisnik (iz JWT-a preko `ICurrentUserService`), vreme (UTC, `TimeProvider`),
   entitet, ključ, akcija, stare i nove vrednosti (JSON), spisak izmenjenih polja.
3. Kod izmene beleži samo polja koja su se **stvarno** promenila; PUT bez stvarne promene ne pravi red.
4. `[AuditMask]` (JMBG) → vrednost se upisuje kao `***`; `[AuditIgnore]` → polje se ne upisuje.
5. Redovi se dodaju u **isti** `SaveChanges`, dakle u istu transakciju: ili se sačuva i izmena i trag, ili ništa.

Zašto Guid ključevi generisani u aplikaciji (`Guid.CreateVersion7()`): ključ novog reda je poznat pre upisa,
pa audit red može da ide u istu transakciju. Kod IDENTITY ključa vrednost postoji tek posle INSERT-a,
pa bi trebalo dva `SaveChanges` (u `SavedChanges`) ili eksplicitna transakcija.

Primer reda (izmena pacijenta):

| Kolona | Vrednost |
|---|---|
| KorisnickoIme | petar.petrovic@ambulanta.local |
| Vreme | 2026-12-05 18:03:11 (UTC) |
| Entitet / Kljuc | Pacijent / 0193…a7 |
| Akcija | Izmena |
| StareVrednosti | `{"Telefon":"064 111 1111","Adresa":"Bulevar oslobođenja 1"}` |
| NoveVrednosti | `{"Telefon":"065 999 0000","Adresa":"Narodnog fronta 20"}` |
| IzmenjenaPolja | Telefon,Adresa |

## 3. Eksperiment

### Uslovi
- Isti kod, ista baza, isti podaci; menja se samo `Audit:Mode` (`Manual` ↔ `Interceptor`).
- Pre svakog ponavljanja `POST /api/dev/reset` briše pacijente, preglede, terapije i audit log.
- 3 ponavljanja po režimu (`scripts/eksperiment.ps1`).

### Scenario (unapred definisan)

| # | Operacija | Korisnik |
|---|---|---|
| 1 | Kreiranje pacijenta A | Petar |
| 2 | Kreiranje pacijenta B | Petar |
| 3 | Izmena pacijenta A (telefon, adresa) | Petar |
| 4 | Izmena pacijenta B (prezime) | **Jelena** |
| 5 | Kreiranje pregleda 1 za A | Petar |
| 6 | Kreiranje pregleda 2 za B | **Jelena** |
| 7 | Izmena dijagnoze pregleda 1 | Petar |
| 8 | Izmena pregleda 2 | **Jelena** |
| 9 | Brisanje pregleda 2 | **Jelena** |
| 10 | Brisanje pacijenta B | Petar |

Dodatno: `POST /api/pregledi/zavrsi-zakazane` (ExecuteUpdate) – ne ulazi u 10, služi za pitanje „šta interceptor ne vidi“.

### Pravila ocenjivanja (ista za oba režima)
Trag je **ispravnog oblika** ako ima: ID i ime korisnika koji je stvarno uradio operaciju, vreme u UTC,
tačan naziv entiteta, ključ, standardnu akciju (Kreiranje/Izmena/Brisanje) i vrednosti
(kreiranje → nove, izmena → stare i nove, brisanje → stare).

### Očekivani rezultat (proveri svojim merenjem)

Prema kodu ručnog audita, u režimu **Manual** očekuje se:

| # | Očekivani status | Zašto |
|---|---|---|
| 1, 2 | OK | jedini „dobar“ ručni audit (ali JMBG otvoreno) |
| 3, 4 | NEPOTPUN | samo opis: nema ID-ja korisnika, ključa ni vrednosti |
| 5, 6 | NEPOTPUN | „INSERT“, entitet „pregled“, bez korisnika, lokalno vreme |
| 7, 8 | NEMA TRAGA | audit zaboravljen |
| 9 | NEPOTPUN | samo opis, bez ključa i obrisanih vrednosti |
| 10 | NEMA TRAGA | audit zaboravljen |

Dakle: trag kod **7/10** operacija, ispravan oblik kod **2/10**. U režimu **Interceptor** očekuje se **10/10 i 10/10**.
U oba režima `ExecuteUpdate` menja red u bazi, a audit zapisa je **0**.

Tabela za prezentaciju (popuni brojevima iz `rezultati/*.md`):

| | Manual | Interceptor |
|---|---|---|
| Operacija sa tragom | _/10 | _/10 |
| Trag ispravnog oblika | _/10 | _/10 |
| Isti rezultat u sva 3 ponavljanja | da/ne | da/ne |
| Prosečno vreme operacije (ms) | | |
| ExecuteUpdate – audit zapisa | 0 | 0 |

Vreme je sporedan podatak: interceptor dodaje jedan INSERT u isti round-trip, pa razlika treba da bude mala.
Na lokalnom računaru razlika od nekoliko ms je u granicama šuma; prvo ponavljanje je sporije zbog zagrevanja.

## 4. Za razmišljanje

**Šta ne sme da se upiše u audit?**
Lozinke i hash lozinki, tokeni (JWT, refresh), SecurityStamp, API ključevi, brojevi kartica. Zato je audit
*opt-in* (`IAuditable`): Identity tabele (`AspNetUsers` sa `PasswordHash`) uopšte nisu obuhvaćene.
Osetljivi lični podaci (JMBG) se maskiraju (`[AuditMask]`): zna se *da* je promenjen, ali ne *na šta*.
Audit log je i sam osetljiv – zato ga čita samo Admin. U zdravstvu se pazi i na dijagnoze (GDPR, posebne kategorije podataka).

**Koje izmene interceptor ne vidi?**
- `ExecuteUpdate` / `ExecuteDelete` – idu direktno u bazu, mimo ChangeTracker-a (pokazano u eksperimentu: 0 zapisa).
- `FromSql`/`ExecuteSql`, stored procedure, izmene iz SSMS-a ili druge aplikacije nad istom bazom.
- Kaskadno brisanje koje radi baza (ON DELETE CASCADE) ako zavisni redovi nisu učitani. Zato `DeletePregled`
  učitava terapije: EF ih tada briše kroz ChangeTracker i interceptor ih vidi.
- Izmene kroz drugi `DbContext` bez registrovanog interceptora.

Ako audit mora da obuhvati baš sve, rešenje je na nivou baze: SQL Server *temporal tables*, *Change Data Capture*,
*SQL Server Audit* ili trigeri. Oni vide sve izmene, ali ne znaju ko je prijavljen u aplikaciji (vide samo korisnika baze).

## 5. Ograničenja i kada nije potrebno
- Ne hvata masovne i SQL izmene (vidi gore).
- Audit tabela brzo raste (JSON stare/nove vrednosti) – treba plan arhiviranja/čuvanja.
- Upis audita je u istoj transakciji: ako upis audita padne, pada i izmena (namerno – bolje nego izmena bez traga).
- Nije potreban za podatke bez zakonske ili poslovne obaveze praćenja (šifarnici, keš, privremeni podaci) –
  tamo je samo trošak.

## 6. Plan prezentacije (~10 min)

1. **Problem (1,5 min)** – propisi; pokaži ručni audit u `Pacijenti/Commands/UpdatePacijentCommand.cs` i zaboravljen u `DeletePacijentCommand.cs`.
2. **Tok zahteva (2 min)** – `PUT /api/pacijenti/{id}`: kontroler → MediatR → ValidationBehavior → handler → UoW → `SaveChanges` → `AuditInterceptor`.
3. **Kod interceptora (2 min)** – `DodajAuditZapise`, `NapraviZapis`, `[AuditMask]`, ista transakcija.
4. **Eksperiment (3 min)** – scenario, pravila ocenjivanja, matrica Manual vs Interceptor, uživo jedan red u SSMS-u
   (`SELECT TOP 20 * FROM AuditLog ORDER BY Id DESC`).
5. **Ograničenje (1 min)** – `ExecuteUpdate` menja red, a audit je 0; kada bi se koristile temporal tables.
