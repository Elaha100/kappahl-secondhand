
# 06 – Teknisk plan

## 1. Inledning

Den tekniska lösningen för Kappahl Second Hand Manager utformas som en webbaserad applikation där butikspersonal kan registrera, bedöma och prissätta second hand-plagg.

Samordnaren ska kunna hantera gemensamma kategorier och prisregler samt följa upp butikernas resultat. Administratören ansvarar för användarkonton och butiker.

Systemet bygger på kundens svar, våra use cases, user stories och den klickbara prototypen.

Detta dokument beskriver den planerade lösningen inför Del B.

## 2. Teknikval

| Område | Teknik |
|---|---|
| Frontend | React, TypeScript och Vite |
| Backend | ASP.NET Core Web API, .NET 10 |
| Programmeringsspråk | C# och TypeScript |
| Databas | PostgreSQL |
| ORM | Entity Framework Core |
| Autentisering | JWT och ASP.NET Core Identity |
| API-dokumentation | OpenAPI |
| Enhetstester | xUnit |
| Integrationstester | WebApplicationFactory |
| Versionshantering | Git och GitHub |
| CI/CD | GitHub Actions |
| Containerhantering | Docker och Docker Compose |

### Motivering av teknikval

.NET 10 används för backend eftersom det passar kursens krav och gör det möjligt att separera affärslogik, databasåtkomst och API.

React används för att skapa ett användarvänligt gränssnitt som kan anpassas efter de tre användarrollerna.

PostgreSQL är en relationsdatabas som passar systemets behov av tydliga kopplingar mellan plagg, inlämningar, butiker, användare och prisregler.

Entity Framework Core används för att hantera databasåtkomst och migreringar.

Docker och GitHub Actions planeras för att skapa en enhetlig utvecklingsmiljö och automatisera tester och driftsättning.

## 3. Domänmodell och ER-diagram

Systemets databas består av sju centrala entiteter.

| Entitet | Ansvar |
|---|---|
| Store | Information om butiker |
| User | Användarkonton, roller och butikstillhörighet |
| Intake | En inlämning som kan innehålla flera plagg |
| Garment | Information, pris och status för varje plagg |
| Category | Gemensamma plaggkategorier |
| PriceRule | Versionshanterade grundpriser och skickfaktorer |
| AuditLog | Historik över ändringar och viktiga händelser |

### ER-diagram

```mermaid
erDiagram
    STORE o|--o{ USER : assigns
    STORE ||--o{ INTAKE : receives
    USER ||--o{ INTAKE : registers
    INTAKE ||--o{ GARMENT : contains
    CATEGORY ||--o{ GARMENT : classifies
    CATEGORY ||--o{ PRICE_RULE : has
    PRICE_RULE ||--o{ GARMENT : determines
    USER ||--o{ AUDIT_LOG : performs
    GARMENT o|--o{ AUDIT_LOG : tracks

    STORE {
        uuid Id PK
        string StoreNumber
        string Name
        bool IsActive
    }

    USER {
        uuid Id PK
        uuid StoreId FK
        string Email
        string PasswordHash
        string Role
        bool IsActive
        int FailedLoginAttempts
        datetime LockoutEnd
    }

    INTAKE {
        uuid Id PK
        uuid StoreId FK
        uuid CreatedBy FK
        string IntakeNumber
        datetime CreatedAt
    }

    GARMENT {
        uuid Id PK
        uuid IntakeId FK
        uuid CategoryId FK
        uuid PriceRuleId FK
        string GarmentNumber
        string Brand
        string Size
        string Condition
        decimal OriginalSuggestedPrice
        decimal CurrentPrice
        string Status
        datetime RegisteredAt
        datetime SoldAt
        datetime RecycledAt
    }

    CATEGORY {
        uuid Id PK
        string Name
        bool IsActive
    }

    PRICE_RULE {
        uuid Id PK
        uuid CategoryId FK
        decimal BasePrice
        decimal FactorA
        decimal FactorB
        decimal FactorC
        datetime EffectiveFrom
    }

    AUDIT_LOG {
        uuid Id PK
        uuid UserId FK
        uuid GarmentId FK
        string EntityType
        uuid EntityId
        string Action
        string OldValue
        string NewValue
        string Reason
        datetime CreatedAt
    }
```

### Relationer och regler

- En butik kan ha flera anställda och inlämningar.
- Butikspersonal tillhör exakt en butik.
- Samordnare och administratörer behöver ingen butikstillhörighet.
- En inlämning kan innehålla flera plagg.
- Varje plagg har ett unikt plaggnummer.
- Varje plagg tillhör en kategori.
- Prisregler versionshanteras så att tidigare plagg behåller sina ursprungliga prisförutsättningar.
- Butiker, användare och kategorier inaktiveras istället för att raderas när historiken behöver bevaras.
- Ändringar av plagg, priser, användare och andra viktiga uppgifter registreras i AuditLog.

Inga personuppgifter om kunder som lämnar in plagg behöver lagras.

## 4. Affärsregler

### 4.1 Registrering

Butikspersonalen registrerar plagg med:

- Varumärke: Kappahl eller Newbie.
- Kategori.
- Storlek.
- Skick: A, B eller C.

Storlekar väljs från fördefinierade listor för respektive varumärke.

Flera plagg kan kopplas till samma inlämning. En påbörjad inlämning ska kunna återupptas under samma dag.

Varje godkänt plagg får ett unikt plaggnummer som personalen använder för att märka plagget.

Plagg som är i sämre skick än C godkänns inte för försäljning.

### 4.2 Prisberäkning

Prisförslaget beräknas enligt:

Prisförslag = grundpris x skickfaktor

| Skick | Beskrivning | Faktor |
|---|---|---:|
| A | Nyskick | 1,0 |
| B | Lätt använt | 0,7 |
| C | Synligt använt | 0,4 |

### Grundpriser för version 1

| Kategori | Grundpris |
|---|---:|
| Överdelar | 80 kr |
| Byxor | 120 kr |
| Klänningar och kjolar | 150 kr |
| Ytterplagg | 300 kr |
| Barnplagg | 60 kr |

Prisförslaget avrundas till hela kronor.

Exempel:

Ett par byxor i skick B får prisförslaget:

120 x 0,7 = 84 kr.

Butikspersonal kan justera priset inom plus eller minus 20 procent av det ursprungliga prisförslaget.

En motivering är obligatorisk vid manuell prisjustering. Upprepade prisjusteringar får inte användas för att kringgå gränsen.

Ändrade centrala prisregler gäller nya plagg. När informationen om ett tidigare registrerat plagg rättas används prisreglerna som gällde vid registreringen.

Sålda plaggs priser får inte ändras.

### 4.3 Plaggstatus

Ett plagg kan ha följande status:

- Tillgängligt
- Sålt
- Återvunnet
- Felregistrerat

```mermaid
flowchart TD
    A[Registrera plagg] --> B{Godkänt skick}
    B -->|Nej| C[Nekas]
    B -->|Ja| D[Tillgängligt]
    D -->|Registrera försäljning| E[Sålt]
    D -->|Bekräfta återvinning| F[Återvunnet]
    D -->|Felregistrering| G[Felregistrerat]
    E -->|Ångra samma dag| D
    F -->|Ångra samma dag| D
```

Plagg som varit osålda i minst 60 dagar visas i återvinningslistan.

Återvinning bekräftas manuellt. Systemet ska inte automatiskt markera ett plagg som återvunnet.

Felregistrerade plagg behåller sin historik men räknas inte med i statistiken.

### 4.4 Inaktivering

En inaktiverad kategori kan inte användas vid nya registreringar.

En inaktiverad butik kan inte registrera nya plagg. Kvarvarande osålda plagg identifieras för återvinning.

Tidigare registreringar och statistik bevaras.

Inaktiverade användarkonton ska inte längre kunna använda systemets skyddade funktioner.

## 5. Systemarkitektur

Applikationen byggs med en lagerindelad arkitektur för att separera användargränssnitt, affärslogik och databasåtkomst.

```mermaid
flowchart TD
    A[Butikspersonal] --> D[React Frontend]
    B[Samordnare] --> D
    C[Administratör] --> D

    D -->|HTTPS och JSON| E[ASP.NET Core Web API]

    E --> F[Autentisering och behörighet]
    F --> G[Application Services]
    G --> H[Domain och affärsregler]
    G --> I[Infrastructure och EF Core]
    I --> J[(PostgreSQL)]
```

### Frontend

Frontend ansvarar för:

- Inloggningssida.
- Rollanpassad navigation.
- Registreringsformulär.
- Plagglistor och sökning.
- Prisjustering och statusändringar.
- Statistik och administration.
- Laddningsindikatorer och felmeddelanden.

### Backend

Backend delas upp i följande lager:

| Lager | Ansvar |
|---|---|
| API | Controllers, endpoints, DTO:er och HTTP-svar |
| Application | Use cases och tjänster |
| Domain | Entiteter och affärsregler |
| Infrastructure | Databas, EF Core och autentisering |

DTO:er används för att bestämma vilka uppgifter som skickas mellan frontend och backend.

Affärsregler och behörighetskontroller utförs i backend. Det räcker inte att dölja knappar i frontend.

### Databas

PostgreSQL lagrar information om plagg, butiker, användare, inlämningar, kategorier, prisregler och historik.

Databasen hanteras genom EF Core-migreringar och fylls med påhittad testdata.

## 6. API-endpoints

API:et byggs enligt REST-principer och använder JSON för kommunikation.

### 6.1 Autentisering – UC-01

| Metod | Endpoint | Funktion |
|---|---|---|
| POST | /api/auth/login | Logga in |
| GET | /api/auth/me | Hämta inloggad användare |

Vid utloggning tas användarens token bort från frontend.

### 6.2 Inlämning och registrering – UC-02

| Metod | Endpoint | Funktion |
|---|---|---|
| POST | /api/intakes | Skapa inlämning |
| GET | /api/intakes | Visa butikens inlämningar |
| GET | /api/intakes/{id} | Visa en inlämning |
| POST | /api/intakes/{id}/garments | Registrera plagg |
| POST | /api/garments/price-preview | Beräkna prisförslag |

### 6.3 Plagghantering – UC-03

| Metod | Endpoint | Funktion |
|---|---|---|
| GET | /api/garments | Sök och visa plagg |
| GET | /api/garments/{id} | Visa plaggdetaljer |
| PATCH | /api/garments/{id} | Rätta plagginformation |
| PATCH | /api/garments/{id}/price | Justera pris |
| GET | /api/garments/{id}/history | Visa ändringshistorik |

Sökning och filtrering görs med exempelvis plaggnummer, varumärke, kategori, storlek och status.

Backend avgör vilken butiks information användaren får se.

### 6.4 Plaggstatus – UC-04

| Metod | Endpoint | Funktion |
|---|---|---|
| POST | /api/garments/{id}/sell | Markera som sålt |
| POST | /api/garments/{id}/undo-sale | Ångra försäljning |
| GET | /api/garments/recycling | Visa återvinningslista |
| POST | /api/garments/{id}/recycle | Bekräfta återvinning |
| POST | /api/garments/{id}/undo-recycling | Ångra återvinning |
| POST | /api/garments/{id}/invalidate | Markera felregistrering |

### 6.5 Kategorier och prisregler – UC-05

| Metod | Endpoint | Funktion |
|---|---|---|
| GET | /api/categories | Visa kategorier |
| POST | /api/categories | Skapa kategori |
| PATCH | /api/categories/{id}/deactivate | Inaktivera kategori |
| GET | /api/price-rules | Visa aktuella prisregler |
| POST | /api/categories/{id}/price-rules | Skapa ny prisregel |

Butikspersonal får läsa aktiva kategorier och de prisuppgifter som behövs vid registrering. Endast samordnaren får ändra centrala regler.

### 6.6 Statistik och uppföljning – UC-06

| Metod | Endpoint | Funktion |
|---|---|---|
| GET | /api/statistics | Visa statistik för samtliga butiker |
| GET | /api/statistics/stores/{id} | Visa statistik för en butik |

Samordnaren använder även plagghanteringens GET-endpoints för att granska samtliga butikernas plagg.

### 6.7 Användarhantering – UC-07

| Metod | Endpoint | Funktion |
|---|---|---|
| GET | /api/users | Visa användare |
| POST | /api/users | Skapa användare |
| PATCH | /api/users/{id} | Uppdatera användare |
| PATCH | /api/users/{id}/deactivate | Inaktivera användare |

### 6.8 Butikshantering – UC-08

| Metod | Endpoint | Funktion |
|---|---|---|
| GET | /api/stores | Visa butiker |
| POST | /api/stores | Skapa butik |
| PATCH | /api/stores/{id} | Uppdatera butik |
| PATCH | /api/stores/{id}/deactivate | Inaktivera butik |

Samordnaren får läsa butikernas grunduppgifter för uppföljning. Endast administratören får administrera butiker.

### HTTP-statuskoder

| Kod | Betydelse |
|---|---|
| 200 | Begäran lyckades |
| 201 | Ny resurs skapades |
| 204 | Åtgärden lyckades utan svarsinnehåll |
| 400 | Ogiltiga uppgifter |
| 401 | Användaren är inte autentiserad |
| 403 | Användaren saknar behörighet |
| 404 | Resursen finns inte eller är inte tillgänglig för användaren |
| 409 | Åtgärden strider mot resursens aktuella status |
| 429 | För många inloggningsförsök |
| 500 | Oväntat serverfel |

Felmeddelanden får inte avslöja känslig information eller interna databasuppgifter.

## 7. Behörighetsmatris

| Funktion | Butikspersonal | Samordnare | Administratör |
|---|---|---|---|
| Logga in och ut | Ja | Ja | Ja |
| Registrera inlämning | Egen butik | Nej | Nej |
| Registrera plagg | Egen butik | Nej | Nej |
| Visa plagg | Egen butik | Alla butiker | Nej |
| Rätta plagginformation | Egen butik | Nej | Nej |
| Justera plaggpris | Egen butik | Nej | Nej |
| Markera som sålt | Egen butik | Nej | Nej |
| Ångra försäljning | Egen butik | Nej | Nej |
| Hantera återvinning | Egen butik | Nej | Nej |
| Hantera felregistrering | Egen butik | Nej | Nej |
| Visa aktiva kategorier | Ja | Ja | Nej |
| Visa prisregler | Ja | Ja | Nej |
| Skapa kategorier | Nej | Ja | Nej |
| Inaktivera kategorier | Nej | Ja | Nej |
| Ändra centrala prisregler | Nej | Ja | Nej |
| Visa försäljningsstatistik | Nej | Alla butiker | Nej |
| Granska plagghistorik | Egen butik | Alla butiker | Nej |
| Visa användarkonton | Nej | Nej | Ja |
| Hantera användarkonton | Nej | Nej | Ja |
| Visa butikernas grunduppgifter | Egen butik | Alla butiker | Alla butiker |
| Hantera butiker | Nej | Nej | Ja |

### Dataavgränsning

Butikspersonal får endast tillgång till plagg och inlämningar som tillhör den egna butiken.

Samordnaren får läsa och följa upp plagg från alla butiker men inte ändra enskilda plagg.

Administratören hanterar användare och butiker men får inte läsa plagg eller försäljningsstatistik.

Butikstillhörighet och roll kontrolleras i backend vid varje skyddad begäran.

## 8. Säkerhet

Systemet ska skyddas genom:

- JWT-baserad autentisering.
- Säker lösenordshashning med ASP.NET Core Identity.
- Rollbaserad behörighetskontroll.
- Kontroll av butikstillhörighet.
- Validering av indata i backend.
- Kontroll av användarens aktiva status.
- Begränsad giltighetstid för åtkomsttoken.
- HTTPS vid driftsättning.
- Loggning av viktiga ändringar.
- Miljövariabler för hemligheter och databasuppgifter.
- Påhittade testkonton och testdata.

### Begränsning av inloggningsförsök

Som extra säkerhetsåtgärd planeras ett tak på fem misslyckade inloggningsförsök.

När gränsen uppnås spärras ytterligare försök tillfälligt.

Den planerade spärrtiden är 15 minuter.

Lösenord och åtkomsttoken får inte sparas i loggar.

### Missbruksberättelser

| ID | Risk | Skydd |
|---|---|---|
| MB-1 | Åtkomst till annan butiks plagg | Kontroll av butikstillhörighet |
| MB-2 | Prisändring på sålt plagg | Kontroll av plaggstatus |
| MB-3 | Kringgå prisgränsen | Validering mot ursprungligt prisförslag |
| MB-4 | Åtkomst med fel roll | Rollbaserad behörighetskontroll |
| MB-5 | Upprepade inloggningsförsök | Tillfällig inloggningsspärr |

## 9. Mätvärden

Två mätvärden används för att bedöma om systemet uppfyller kundens behov.

### Mätvärde 1 – Registreringstid per plagg

Syftet är att undersöka om butikspersonal kan registrera plagg tillräckligt snabbt.

Kundens mål är att registreringen ska ta mindre än en minut per plagg.

Mätningen genomförs genom att registrera minst tio påhittade plagg och mäta tiden från påbörjad plaggregistrering till att plagget har sparats och plaggnumret visas.

Formel:

Genomsnittlig registreringstid =
Total registreringstid / Antal registrerade plagg

Målet är att varje registrering ska kunna genomföras på mindre än 60 sekunder. Både enskilda tider och genomsnitt redovisas.

### Mätvärde 2 – Andel plagg sålda inom 30 dagar

Syftet är att följa upp hur snabbt registrerade plagg säljs.

Kundens mål är att minst 50 procent av plaggen säljs inom 30 dagar.

Formel:

Andel sålda inom 30 dagar =
(Antal giltiga plagg sålda inom 30 dagar /
Antal giltiga plagg registrerade för minst 30 dagar sedan) x 100

Regler för beräkningen:

- Endast plagg registrerade för minst 30 dagar sedan ingår i underlaget.
- Felregistrerade plagg utesluts.
- Återvunna plagg räknas som osålda.
- Tiden räknas från registreringsdatumet.
- Om underlaget är tomt visas att tillräcklig data saknas.

Målet är minst 50 procent.

Mätvärdet verifieras med påhittad historisk testdata. Resultatet visar att systemet kan beräkna måluppfyllelsen korrekt, inte att den verkliga verksamheten har uppnått försäljningsmålet.

Båda mätvärdenas faktiska testresultat dokumenteras i huvud-README under Del B.

## 10. Teststrategi

Systemet ska testas med minst tio enhetstester och fem integrationstester.

### Planerade enhetstester

1. Prisberäkning för skick A.
2. Prisberäkning för skick B.
3. Prisberäkning för skick C.
4. Avrundning av prisförslag.
5. Tillåten manuell prisjustering.
6. Prisjustering utanför tillåten gräns.
7. Upprepade prisjusteringar.
8. Prisändring på sålt plagg nekas.
9. Återvinning efter 60 dagar.
10. Beräkning av 30-dagarsmålet.
11. Felregistrerade plagg utesluts från statistik.
12. Tidigare prisregler används vid rättning.

### Planerade integrationstester

1. Inloggning med giltiga uppgifter lyckas.
2. Skyddad endpoint utan inloggning ger HTTP 401.
3. Butikspersonal nekas åtkomst till annan butiks plagg.
4. Användare med fel roll nekas skyddad funktion.
5. Registrering av plagg sparas korrekt i databasen.
6. Prisändring på sålt plagg nekas även genom API.
7. Inaktiverade användare nekas åtkomst.
8. Upprepade misslyckade inloggningsförsök aktiverar spärren.

Testerna kopplas till acceptanskriterierna i user stories och missbruksberättelser.

## 11. CI/CD och utvecklingsprocess

GitHub Actions används för att automatiskt bygga och testa applikationen vid pull requests.

Planerat arbetsflöde:

1. Välj en user story från GitHub Project.
2. Flytta uppgiften till In Progress.
3. Skapa en separat Git-branch för storyn.
4. Implementera funktionen och tillhörande tester.
5. Skapa en pull request.
6. Koppla pull request till uppgiften med Closes #issue-nummer.
7. Kontrollera att automatiska tester lyckas.
8. Merga pull request när kraven är uppfyllda.
9. Kontrollera att uppgiften flyttas till Done.

Docker Compose planeras för att starta frontend, backend och databas i en gemensam miljö.

Automatisk driftsättning genom GitHub Actions planeras som en del av VG-kraven.

Applikationen ska publiceras på en publik adress med påhittad testdata.


## 12. Avgränsningar och tekniska antaganden

Version 1 fokuserar på kundens viktigaste funktioner.
Prioriteringen följer MoSCoW enligt docs/04-user-stories.md.

### Funktioner med prioritet Should

- Ångra återvinning (US-1.9).
- Skapa och inaktivera kategorier (US-2.1).
- Hantera butiker (US-3.3).
- Begränsning av inloggningsförsök (MB-5),
  planerat säkerhetstillägg för VG.

Must-funktionerna implementeras först.
Befintliga kategorier och butiker finns i testdata
så att huvudflödet fungerar utan Should-funktionerna.

### Funktioner utanför den obligatoriska versionen

- Webbshop.
- Kassaintegration.
- Betalningshantering.
- Säsongsbaserad prissättning.
- Bildhantering.
- Streckkodsskanning.
- Lagring av kunduppgifter.

### Genomsnittlig tid på hängaren

Tid på hängaren beräknas från plaggets
registreringsdatum enligt följande:

- Sålda plagg: från registrering till försäljning.
- Återvunna plagg: från registrering till återvinning.
- Tillgängliga plagg: från registrering till dagens datum.
- Felregistrerade plagg: utesluts från beräkningen.

Genomsnittlig tid på hängaren beräknas genom
att summera antalet dagar för samtliga giltiga
plagg och dividera med antalet giltiga plagg.

Om underlag saknas visas ett tydligt meddelande.

Återvunna plagg räknas som osålda i
försäljningsstatistiken.

Definitionen överensstämmer med statistikvyn V06
och US-2.3 i docs/04-user-stories.md.

### Tekniska beslut

- Samma dag beräknas enligt svensk tidszon.
- Tidsstämplar lagras i UTC.
- Inloggningsspärren planeras till 15 minuter
  och ingår i MB-5 (Should).
- Kappahl använder fördefinierade storlekar XS–XXL.
- Newbie använder fördefinierade barnstorlekar
  i centimeter. Fri text används inte.
- Vid korrigering används prisreglerna som gällde
  vid plaggets registrering.

### Kvarstående tekniska antaganden

- Vid korrigering av kategori används prisregeln
  som gällde för den korrigerade kategorin vid
  plaggets registrering.
- Om en korrigering gör en tidigare prisjustering
  ogiltig måste prisjusteringen omprövas och loggas.
- Kvarvarande osålda plagg i en inaktiverad butik
  visas för återvinningshantering utan att status
  automatiskt ändras. Behörigheten för att slutföra
  detta behöver förtydligas.

## 13. Koppling till tidigare dokumentation

- [Företagsbeskrivning](01-foretaget.md)
- [Kundfrågor och svar](02-kundfragor.md)
- [Use cases](03-use-cases.md)
- [User stories och missbruksberättelser](04-user-stories.md)
- [Design och prototyp](05-design/README.md)
- [GitHub Project – projektvyer](board/README.md)
- [GitHub Project](https://github.com/users/Elaha100/projects/1)

Den tekniska planen utgår från kundens behov och fungerar som grund för implementationen i Del B.
