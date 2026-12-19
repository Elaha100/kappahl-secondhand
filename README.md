
# Kappahl – Second Hand Manager

## Om projektet

Kappahl Second Hand Manager är ett fiktivt system för registrering, bedömning, prissättning och uppföljning av second hand-plagg.

Syftet är att effektivisera butikernas hantering av second hand-plagg och skapa en enhetlig prissättning samt ge huvudkontoret bättre möjligheter till uppföljning.

Projektet genomförs som en individuell inlämningsuppgift inom utbildningen Systemutvecklare .NET på NBI/Handelsakademin.

## Användarroller

- Butikspersonal – registrerar och hanterar plagg i den egna butiken.
- Samordnare – hanterar kategorier, prisregler och följer upp butikernas resultat.
- Administratör – hanterar användarkonton och butiker.

## Del A – Förstå kunden

| Dokument | Innehåll |
|---|---|
| [01 – Företaget](docs/01-foretaget.md) | Företagsbeskrivning, intressenter, personas och scope |
| [02 – Kundfrågor](docs/02-kundfragor.md) | Kundfrågor, svar och kravanalys |
| [03 – Use cases](docs/03-use-cases.md) | Use cases och use case-diagram |
| [04 – User stories](docs/04-user-stories.md) | User stories, prioriteringar och missbruksberättelser |
| [05 – Design](docs/05-design/README.md) | Skisser, wireframes och klickbar prototyp |
| [06 – Teknisk plan](docs/06-teknisk-plan.md) | Domänmodell, arkitektur, API, behörigheter och mätvärden |
| [GitHub Project – Skärmbilder](docs/board/README.md) | Board, Table, Roadmap och Must |
| [AI-logg](docs/ai-logg.md) | Dokumentation av AI-användning |

## Projektplanering

Projektet planeras och följs upp i GitHub Project.

- 3 epics
- 15 user stories
- 5 missbruksberättelser
- 4 projektvyer
- 29 av 29 projektobjekt i Done
- Samtliga issues och epics stängda
- Automatiserade statusändringar

[Öppna GitHub Project](https://github.com/users/Elaha100/projects/1)

## Klickbar prototyp

[Öppna prototypen](https://claude.ai/artifact/8SvTDmCkJeKD5yKkLi8Lum)

## Tekniker

- ASP.NET Core Web API – .NET 10
- C#
- React och TypeScript
- PostgreSQL
- Entity Framework Core
- JWT
- xUnit
- Docker
- GitHub Actions

## Del B – Bygg och leverera

### Publicerad applikation

- [Second Hand Manager](https://kappahl-secondhand-vj0z.onrender.com)
- [GitHub Project](https://github.com/users/Elaha100/projects/1)
- [GitHub Actions](https://github.com/Elaha100/kappahl-secondhand/actions)

Applikationen är publicerad på Render med PostgreSQL hos Neon.
Frontend och backend byggs i en gemensam Docker-image.

Den kostnadsfria hostinginstansen kan behöva tid för att starta efter inaktivitet.

### Implementerade funktioner

**Butikspersonal**

- Registrering av inlämningar och plagg.
- Automatiska prisförslag baserade på kategori och skick.
- Prisjustering inom ±20 procent av ursprungligt prisförslag, med motivering.
- Sökning, rättning och ändringshistorik.
- Försäljning och möjlighet att ångra samma kalenderdag.
- Återvinning av osålda plagg efter minst 60 dagar samt återställning samma dag.

**Samordnare**

- Plaggöversikt för samtliga butiker.
- Hantering av kategorier och centrala prisregler.
- Statistik och uppföljning av försäljningsmål.
- Läsåtkomst till ändringshistorik.

**Administratör**

- Hantering av användarkonton och butiker.
- Tilldelning av roller och butikstillhörighet.
- Inaktivering av användare och butiker.

### Lokal installation med Docker

Förutsättningar: Git, Docker Desktop och PowerShell.

Klona projektet:

```powershell
git clone https://github.com/Elaha100/kappahl-secondhand.git
cd kappahl-secondhand
```

Skapa en lokal miljöfil om den inte redan finns:

```powershell
if (-not (Test-Path .env)) {
    Copy-Item .env.example .env
}
notepad .env
```

Ersätt lösenordsplatshållaren i .env med ett eget lokalt lösenord.
Om en befintlig databasvolym används måste lösenordet överensstämma med den databasens lösenord.

Generera en JWT-nyckel och ange ett fiktivt lokalt demolösenord:

```powershell
$bytes = New-Object byte[] 32
$rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
$rng.GetBytes($bytes)
$env:JWT_KEY = [Convert]::ToBase64String($bytes)
$rng.Dispose()
$env:DEMO_PASSWORD = "SecondHandDemo!2026"
```

Starta applikationen och databasen:

```powershell
docker compose -f docker-compose.yml -f docker-compose.app.yml up -d --build
```

Öppna http://localhost:8080.

Stoppa tjänsterna utan att radera databasens innehåll:

```powershell
docker compose -f docker-compose.yml -f docker-compose.app.yml down
```

### Testkonton

| Roll | E-post |
|---|---|
| Butikspersonal Nord | staff.nord@kappahl.example |
| Butikspersonal Syd | staff.syd@kappahl.example |
| Samordnare | coordinator@kappahl.example |
| Administratör | admin@kappahl.example |

Lokalt demolösenord: `SecondHandDemo!2026`.

Den publicerade miljön använder ett separat demolösenord som lämnas till läraren privat. Inga verkliga databaslösenord eller JWT-nycklar ska publiceras i repositoryt.

### Automatiserade tester och CI

- 47 av 47 automatiserade tester godkända lokalt.
- 0 misslyckade tester.
- GitHub Actions bygger och testar backend.
- Frontend kontrolleras med ESLint och produktionsbygge.
- Docker-image byggs och verifieras med ett automatiserat smoke test.
- Samtliga tre CI-kontroller godkändes i pull request #43.

Integrationstester körs mot en separat testdatabas.

### Säkerhetsgranskning

Den publicerade applikationen verifierades genom åtta kontroller med curl den 19 december 2026.

| Kontroll | Förväntad HTTP-status | Resultat |
|---|---:|---:|
| Health check | 200 | 200 |
| Plagg utan inloggning | 401 | 401 |
| Butikspersonal läser plagg | 200 | 200 |
| Butikspersonal läser användare | 403 | 403 |
| Samordnare läser statistik | 200 | 200 |
| Samordnare läser användare | 403 | 403 |
| Admin läser användare | 200 | 200 |
| Admin läser plagg | 403 | 403 |

Samtliga åtta kontroller gav förväntat resultat. Dessa kontroller kompletterar integrationstesterna, inklusive missbruksberättelserna och kontroller av att nekade ändringar inte påverkar databasen.

Säkerhetsåtgärder omfattar JWT, rollbaserad åtkomst, butiksspecifik behörighet, lösenordskrav, kontospärrar, validering i backend och ändringshistorik.

### Mätvärden

#### 1. Registreringstid per plagg

Kundens krav är mindre än 60 sekunder per plagg.

Vid manuell användning uppskattades registreringstiden till cirka 30 sekunder per plagg. En fullständig tidsmätning med tio individuellt uppmätta registreringar återstår. Uppskattningen ska därför inte betraktas som ett verifierat genomsnitt.

#### 2. Andel sålda inom 30 dagar

Kundens mål är minst 50 procent.

Integrationstestet `StatisticsCountsValidGarmentsAndMatureCohort` verifierar beräkningen med fem fiktiva plagg:

| Plagg | Registrerat för | Utfall | Ingår i underlaget |
|---|---:|---|---|
| Tidigt sålt | 40 dagar | Sålt efter 10 dagar | Ja |
| Sent sålt | 45 dagar | Sålt efter 45 dagar | Ja |
| Återvunnet | 65 dagar | Osålt | Ja |
| Felregistrerat | 70 dagar | Ogiltigt | Nej |
| Nyligen registrerat | 1 dag | Sålt | Nej |

De fem tillagda testplaggen bidrar med ett sålt plagg inom 30 dagar och tre giltiga plagg i underlaget.

1 / 3 × 100 = 33,3 procent för denna delmängd.

Integrationstestet jämför API-resultatet med den förväntade beräkningen för hela testbutikens underlag, inklusive eventuella tidigare testplagg. Testet godkändes. Resultatet visar korrekt beräkning, inte verklig försäljningsstatistik för Kappahl.

### Driftsättning

Render används för hosting och Neon för PostgreSQL. Konfiguration och lösenord anges genom miljövariabler.

Den första publiceringen misslyckades på grund av fel format på databasanslutningen. Efter korrigering av anslutningssträngen lyckades publiceringen på 41,8 sekunder.

Automatisk publicering efter godkända CI-kontroller har konfigurerats. Automatisk publicering verifierades den 19 december 2026 efter merge av pull request #44. Commit 08502a6 publicerades automatiskt med godkänt resultat.

### Reflektion

En viktig del av utvecklingen har varit att flytta affärsregler och behörighetskontroller till backend, så att de gäller även när ett API anropas direkt.

Integrationstesterna har gjort det möjligt att kontrollera både normala användarflöden och missbruksberättelser. Docker och GitHub Actions ger en mer reproducerbar bygg- och testmiljö.

Driftsättningen visade också betydelsen av korrekt miljökonfiguration, särskilt vid anslutning till en extern databas.

Fortsatt utveckling kan omfatta fullständig användbarhetsmätning, förbättrad mobilanpassning och vidare testning av samtidiga ändringar.

### Demonstrationsvideo

[Se demonstrationsvideon på Loom](https://www.loom.com/share/6d2ce86480104edb9efd547babee39fb)

## Avgränsning

Projektet är ett utbildningscase inspirerat av Kappahl och är inte ett uppdrag från företaget. Endast påhittad testdata används.

## Utvecklare

Elaha Sultani
