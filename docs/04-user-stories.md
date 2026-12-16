# 04 – User stories och missbruksberättelser

## Inledning

Följande user stories bygger på kundens behov,
kundfrågorna och de use cases som tagits fram.

Varje user story beskriver användarens behov,
nyttan med funktionen och vilka acceptanskriterier
som måste uppfyllas.

## Prioritering enligt MoSCoW

- Must: Måste finnas i första versionen.
- Should: Viktigt, men kan vänta vid behov.
- Could: Bra att ha om tid finns.
- Won't: Ingår inte i första versionen.

## Epic 1 – Inlämning och plagghantering

### US-1.1 – Hantera inlämningar

**User story:** Som butikspersonal vill jag kunna
registrera flera plagg inom samma inlämning för
att förenkla arbetet när en kund lämnar in kläder.

**Prioritet:** Must

**Use case:** UC-02

**Prototypvy:** V02 – Registrera plagg

**Acceptanskriterier:**

- [ ] Givet att personalen är inloggad, när en ny
  inlämning skapas, så får den ett inlämningsnummer.
- [ ] Givet en befintlig inlämning från samma dag,
  när personalen öppnar den, så kan fler plagg läggas till.
- [ ] Givet att personalen avbryter registreringen,
  när inlämningen öppnas igen, så finns tidigare
  sparade plagg kvar.
- [ ] Givet en inlämning från en tidigare dag,
  när personalen försöker lägga till ett plagg,
  så nekas handlingen.

### US-1.2 – Registrera och prissätta plagg

**User story:** Som butikspersonal vill jag kunna
registrera ett plagg och få ett automatiskt
prisförslag för att arbeta snabbt och enhetligt.

**Prioritet:** Must

**Use case:** UC-02

**Prototypvy:** V02 – Registrera plagg

**Acceptanskriterier:**

- [ ] Givet att personalen registrerar ett plagg,
  när varumärke, kategori, storlek och skick anges,
  så beräknas ett prisförslag automatiskt.
- [ ] Givet ett grundpris på 80 kr och skick B,
  när priset beräknas, så visas 56 kr.
- [ ] Givet valt varumärke, när storlek ska anges,
  så visas endast fördefinierade, giltiga storlekar för varumärket. Barnstorlekar för Newbie anges i centimeter, inte som fri text.
- [ ] Givet att alla uppgifter är giltiga,
  när plagget sparas, så skapas ett plaggnummer
  och prisförslaget sparas.
- [ ] Givet att obligatoriska uppgifter saknas
  eller är ogiltiga, när personalen försöker spara,
  så nekas registreringen.
- [ ] Givet att plaggets skick är sämre än C,
  när personalen försöker registrera det,
  så nekas registreringen.

### US-1.3 – Söka och visa butikens plagg

**User story:** Som butikspersonal vill jag kunna
söka bland min butiks plagg för att snabbt hitta
rätt registrering.

**Prioritet:** Must

**Use case:** UC-03

**Prototypvy:** V03 – Butikens plagg

**Acceptanskriterier:**

- [ ] Givet att personalen är inloggad,
  när plagglistan öppnas, så visas endast
  den egna butikens plagg.
- [ ] Givet ett giltigt plaggnummer,
  när personalen söker, så visas rätt plagg.
- [ ] Givet att plaggnumret saknas,
  när personalen söker efter varumärke,
  storlek eller kategori, så visas matchande plagg.

### US-1.4 – Rätta plagginformation

**User story:** Som butikspersonal vill jag kunna
rätta felaktiga uppgifter för att informationen
om plaggen ska vara korrekt.

**Prioritet:** Must

**Use case:** UC-03

**Prototypvy:** V04 – Plaggdetaljer

**Acceptanskriterier:**

- [ ] Givet ett osålt plagg i den egna butiken,
  när personalen rättar storlek, kategori eller skick,
  så sparas giltiga ändringar.
- [ ] Givet att plaggets skick rättas,
  när prisförslaget räknas om, så används
  prisreglerna från registreringstillfället.
- [ ] Givet ett sålt plagg,
  när personalen försöker ändra uppgifterna,
  så nekas ändringen.
- [ ] Givet en genomförd ändring,
  när historiken granskas, så finns information
  om vem som ändrade vad och när.

### US-1.5 – Justera pris

**User story:** Som butikspersonal vill jag kunna
justera ett pris inom tillåtna gränser för att
anpassa priset efter plaggets individuella skick.

**Prioritet:** Must

**Use case:** UC-03

**Prototypvy:** V04 – Plaggdetaljer och V02 – Registrera plagg

**Acceptanskriterier:**

- [ ] Givet ett ursprungligt prisförslag på 100 kr,
  när personalen anger 120 kr med motivering,
  så godkänns prisjusteringen.
- [ ] Givet samma prisförslag,
  när personalen anger ett pris under 80 kr
  eller över 120 kr, så nekas ändringen.
- [ ] Givet en tidigare prisjustering,
  när ytterligare en justering görs,
  så kontrolleras gränsen fortfarande mot
  det ursprungliga prisförslaget.
- [ ] Givet att en motivering saknas,
  när priset justeras, så nekas ändringen.
- [ ] Givet en godkänd prisjustering,
  när historiken granskas, så finns pris,
  motivering, användare och tidpunkt sparade.

### US-1.6 – Markera plagg som sålt

**User story:** Som butikspersonal vill jag kunna
markera ett plagg som sålt för att försäljningen
ska kunna följas upp.

**Prioritet:** Must

**Use case:** UC-04

**Prototypvy:** V04 – Plaggdetaljer

**Acceptanskriterier:**

- [ ] Givet ett tillgängligt plagg,
  när personalen markerar det som sålt,
  så sparas status och försäljningsdatum.
- [ ] Givet ett sålt plagg,
  när personalen försöker ändra priset,
  så nekas ändringen.
- [ ] Givet en felaktig försäljningsmarkering,
  när personalen ångrar den samma dag,
  så återställs plaggets tidigare status.
- [ ] Givet en försäljning från en tidigare dag,
  när personalen försöker ångra den,
  så nekas handlingen.

### US-1.7 – Hantera återvinning

**User story:** Som butikspersonal vill jag kunna
se plagg som varit osålda i minst 60 dagar för
att hantera återvinningen i rätt tid.

**Prioritet:** Must

**Use case:** UC-04

**Prototypvy:** V05 – Återvinning

**Acceptanskriterier:**

- [ ] Givet ett plagg som varit osålt i minst
  60 dagar, när återvinningslistan öppnas,
  så visas plagget.
- [ ] Givet ett tillgängligt plagg i listan,
  när personalen bekräftar återvinning,
  så ändras status till Återvunnet.
- [ ] Givet att 60 dagar har passerat,
  när ingen bekräftelse har gjorts,
  så ändras inte plaggets status automatiskt.
Möjligheten att ångra återvinning hanteras separat i US-1.9 (Should).

### US-1.8 – Hantera felregistreringar

**User story:** Som butikspersonal vill jag kunna
markera en felaktig registrering för att undvika
dubbelregistrering och felaktig statistik.

**Prioritet:** Must

**Use case:** UC-04

**Prototypvy:** V04 – Plaggdetaljer

**Acceptanskriterier:**

- [ ] Givet ett felaktigt registrerat plagg,
  när personalen anger en motivering och
  markerar det som Felregistrerad,
  så sparas ändringen.
- [ ] Givet att motivering saknas,
  när personalen försöker markera plagget
  som Felregistrerad, så nekas handlingen.
- [ ] Givet ett felregistrerat plagg,
  när statistiken beräknas, så utesluts plagget.
- [ ] Givet ett felregistrerat plagg,
  när historiken granskas, så finns
  registreringen och motiveringen kvar.

### US-1.9 – Ångra återvinning

**User story:** Som butikspersonal vill jag kunna ångra en felaktig återvinningsmarkering samma dag för att återställa rätt plaggstatus.

**Prioritet:** Should

**Use case:** UC-04

**Prototypvy:** V05 – Återvinning

**Acceptanskriterier:**

- [ ] Givet en felaktig återvinningsmarkering,
  när personalen ångrar den samma dag,
  så återställs tidigare status och ändringen loggas.
- [ ] Givet en återvinning från en tidigare dag,
  när personalen försöker ångra den,
  så nekas handlingen.

---

## Epic 2 – Prisregler och uppföljning

### US-2.1 – Hantera kategorier

**User story:** Som samordnare vill jag kunna
skapa och inaktivera kategorier för att hålla
sortimentet aktuellt utan att förlora historik.

**Prioritet:** Should

**Use case:** UC-05

**Prototypvy:** V08 – Kategorier och prisregler

**Acceptanskriterier:**

- [ ] Givet att samordnaren är inloggad,
  när en giltig kategori skapas,
  så blir den tillgänglig för registrering.
- [ ] Givet en befintlig kategori,
  när den inaktiveras, så kan den inte väljas
  vid registrering av nya plagg.
- [ ] Givet tidigare registrerade plagg,
  när deras kategori inaktiveras,
  så behåller plaggen kategorin och finns
  kvar i statistiken.

### US-2.2 – Hantera centrala prisregler

**User story:** Som samordnare vill jag kunna
ändra kategoriernas grundpriser för att
säkerställa enhetlig prissättning i alla butiker.

**Prioritet:** Must

**Use case:** UC-05

**Prototypvy:** V08 – Kategorier och prisregler

**Acceptanskriterier:**

- [ ] Givet en befintlig kategori,
  när samordnaren anger ett giltigt grundpris,
  så sparas den nya prisregeln.
- [ ] Givet en ny prisregel,
  när ett nytt plagg registreras,
  så används den nya regeln.
- [ ] Givet tidigare registrerade plagg,
  när en prisregel ändras,
  så påverkas inte deras befintliga priser.
- [ ] Givet ett ogiltigt grundpris,
  när samordnaren försöker spara,
  så nekas ändringen.
- [ ] Givet en sparad prisregel,
  när historiken granskas, så framgår
  vem som ändrade regeln och när.

### US-2.3 – Följa upp statistik

**User story:** Som samordnare vill jag kunna
se statistik per butik för att följa upp
second hand-verksamhetens resultat.

**Prioritet:** Must

**Use case:** UC-06

**Prototypvy:** V06 – Statistik

**Acceptanskriterier:**

- [ ] Givet registrerade plagg från flera butiker,
  när statistikvyn öppnas, så visas antal
  inlämnade plagg, andel sålda och genomsnittlig
  tid på hängaren per butik.
- [ ] Givet giltiga plagg som är sålda, återvunna eller fortfarande tillgängliga,
  när genomsnittlig tid på hängaren beräknas,
  så räknas tiden från registrering till försäljning, återvinning respektive dagens datum. Felregistrerade plagg utesluts.
- [ ] Givet återvunna plagg,
  när andelen sålda beräknas,
  så räknas återvunna plagg som osålda.
- [ ] Givet felregistrerade plagg,
  när statistiken beräknas,
  så räknas dessa inte med.
- [ ] Givet tio giltiga plagg som registrerades
  för minst 30 dagar sedan, varav fem såldes
  inom 30 dagar, när måluppfyllelsen beräknas,
  så visas 50 procent.
- [ ] Givet plagg som registrerades för mindre
  än 30 dagar sedan, när 30-dagarsmålet beräknas,
  så utesluts dessa från beräkningen.
- [ ] Givet att underlag saknas,
  när ett mätvärde ska visas,
  så visas ett tydligt meddelande.

### US-2.4 – Granska plagg och prisjusteringar

**User story:** Som samordnare vill jag kunna
granska samtliga butikernas plagg och
prisjusteringar för att kontrollera att
verksamheten följer de gemensamma reglerna.

**Prioritet:** Must

**Use case:** UC-06

**Prototypvy:** V07 – Samordnarens plaggöversikt

**Acceptanskriterier:**

- [ ] Givet att samordnaren är inloggad,
  när plaggöversikten öppnas,
  så kan plagg från alla butiker visas.
- [ ] Givet ett plagg med prisjusteringar,
  när samordnaren granskar plagget,
  så visas prisjusteringar och motiveringar.
- [ ] Givet en inaktiverad butik,
  när samordnaren granskar historiken,
  så finns tidigare registrerade plagg kvar.
- [ ] Givet en inloggad samordnare,
  när samordnaren försöker ändra ett enskilt plagg,
  så nekas handlingen.

---

## Epic 3 – Administration och säkerhet

### US-3.1 – Säker inloggning

**User story:** Som användare vill jag kunna
logga in säkert för att få tillgång till
de funktioner som tillhör min roll.

**Prioritet:** Must

**Use case:** UC-01

**Prototypvy:** V01 – Inloggning

**Acceptanskriterier:**

- [ ] Givet ett aktivt konto med giltiga
  inloggningsuppgifter, när användaren loggar in,
  så visas rätt startsida för användarens roll.
- [ ] Givet felaktiga inloggningsuppgifter,
  när användaren försöker logga in,
  så nekas inloggningen.
- [ ] Givet ett inaktiverat konto,
  när användaren försöker logga in,
  så nekas inloggningen.
- [ ] Givet en inloggad användare,
  när användaren loggar ut,
  så avslutas den aktuella sessionen i appen.

Tak för upprepade inloggningsförsök hanteras separat i MB-5 (Should, planerat VG-tillägg).

### US-3.2 – Hantera användarkonton

**User story:** Som administratör vill jag kunna
skapa, uppdatera och inaktivera användarkonton
för att säkerställa korrekta behörigheter.

**Prioritet:** Must

**Use case:** UC-07

**Prototypvy:** V09 – Användarhantering

**Acceptanskriterier:**

- [ ] Givet att administratören är inloggad,
  när giltiga användaruppgifter och en roll anges,
  så kan ett användarkonto skapas.
- [ ] Givet rollen butikspersonal,
  när kontot skapas, så kopplas användaren
  till exakt en giltig butik.
- [ ] Givet ett befintligt användarkonto,
  när administratören uppdaterar kontot,
  så sparas giltiga ändringar.
- [ ] Givet en anställd som slutar,
  när kontot inaktiveras,
  så nekas fortsatt åtkomst till systemet.
- [ ] Givet ett inaktiverat konto,
  när tidigare historik granskas,
  så finns personens registreringar kvar.

### US-3.3 – Hantera butiker

**User story:** Som administratör vill jag kunna
skapa, uppdatera och inaktivera butiker för att
hålla organisationens uppgifter aktuella.

**Prioritet:** Should

**Use case:** UC-08

**Prototypvy:** V10 – Butikshantering

**Acceptanskriterier:**

- [ ] Givet att administratören är inloggad,
  när giltiga butiksuppgifter anges,
  så kan en ny butik skapas.
- [ ] Givet en befintlig butik,
  när administratören uppdaterar uppgifterna,
  så sparas giltiga ändringar.
- [ ] Givet en inaktiverad butik,
  när personalen försöker registrera nya plagg,
  så nekas registreringen.
- [ ] Givet att en butik inaktiveras,
  när kvarvarande osålda plagg hanteras,
  så omfattas dessa av återvinningsprocessen.
- [ ] Givet en inaktiverad butik,
  när samordnaren granskar dess historik,
  så finns tidigare plagg och statistik kvar.

---

## Missbruksberättelser

Missbruksberättelser beskriver handlingar som
systemet måste förhindra. Behörighetskontroller
och validering ska genomföras i backend.

### MB-1 – Åtkomst till en annan butiks plagg

**Missbruksberättelse:** Som obehörig butikspersonal
försöker jag se eller ändra en annan butiks plagg.

**Prioritet:** Must

**Use case:** UC-03 och UC-04

**Acceptanskriterier:**

- [ ] Givet personal från butik A,
  när användaren begär ett plagg från butik B,
  så nekas åtkomsten med HTTP 403 eller 404.
- [ ] Givet samma användare,
  när ett plagg från butik B försöker ändras,
  så nekas handlingen och ingen data ändras.

### MB-2 – Ändra pris på ett sålt plagg

**Missbruksberättelse:** Som butikspersonal
försöker jag ändra priset på ett redan sålt plagg.

**Prioritet:** Must

**Use case:** UC-04

**Acceptanskriterier:**

- [ ] Givet ett sålt plagg,
  när en prisändring skickas till systemets API,
  så nekas ändringen.
- [ ] Givet den nekade ändringen,
  när plagget hämtas igen,
  så är det tidigare priset oförändrat.

### MB-3 – Kringgå prisgränsen

**Missbruksberättelse:** Som butikspersonal
försöker jag kringgå prisgränsen genom att
justera priset flera gånger.

**Prioritet:** Must

**Use case:** UC-03

**Acceptanskriterier:**

- [ ] Givet ett ursprungligt prisförslag på
  100 kr som justerats till 120 kr,
  när personalen försöker höja priset till
  144 kr, så nekas ändringen.
- [ ] Givet den nekade ändringen,
  när plagget hämtas igen,
  så är priset fortfarande 120 kr.

### MB-4 – Använda funktioner utan rätt roll

**Missbruksberättelse:** Som användare försöker
jag använda funktioner utanför min behörighet.

**Prioritet:** Must

**Use case:** UC-05, UC-06, UC-07 och UC-08

**Acceptanskriterier:**

- [ ] Givet butikspersonal,
  när användaren försöker ändra centrala
  prisregler, så returneras HTTP 403.
- [ ] Givet en samordnare,
  när användaren försöker ändra ett plagg,
  så returneras HTTP 403.
- [ ] Givet en administratör,
  när användaren försöker läsa plagg eller
  statistik, så returneras HTTP 403.
- [ ] Givet en oinloggad användare,
  när en skyddad API-endpoint anropas,
  så returneras HTTP 401.

### MB-5 – Upprepade inloggningsförsök

**Missbruksberättelse:** Som obehörig användare
försöker jag gissa ett kontos lösenord genom
upprepade inloggningsförsök.

**Prioritet:** Should

**Use case:** UC-01

**Acceptanskriterier:**

- [ ] Givet fem misslyckade inloggningsförsök
  i följd, när ytterligare ett försök görs,
  så nekas inloggningen under spärrtiden.
- [ ] Givet ett spärrat konto,
  när kontot försöker logga in under spärrtiden,
  så ges ingen åtkomst till skyddade funktioner.

---

## MoSCoW – Sammanställning

| Prioritet | Funktioner |
|---|---|
| Must | US-1.1–US-1.8 (butikens huvudflöde), US-2.2–US-2.4 (prisregler, statistik och granskning), US-3.1–US-3.2 (inloggning och användarkonton) samt MB-1–MB-4 |
| Should | US-1.9 (ångra återvinning), US-2.1 (hantera kategorier), US-3.3 (hantera butiker) och MB-5 (tak för inloggningsförsök, planerat VG-tillägg) |
| Could | Streckkoder, plaggbilder och rabattkoder |
| Won't | Webbshop, betalningar, kassaintegration, kunduppgifter och statistik över nekade plagg |

Must omfattar 13 user stories och fyra missbruksberättelser. Should omfattar tre user stories och en missbruksberättelse. Must byggs först. Befintliga kategorier och butiker finns i testdata så att huvudflödet och prisreglerna fungerar även om administrationsfunktionerna för kategorier och butiker skjuts upp. Should byggs när de obligatoriska funktionerna fungerar. MB-5 är det planerade tillägget för VG och behöver genomföras om detta VG-krav ska uppfyllas genom begränsning av inloggningsförsök. Grundläggande autentisering, behörighetskontroller och validering är fortfarande Must.

Could ingår inte i den planerade första versionen, om det inte finns tid efter Must och Should. Won't ingår inte i första versionen.

## Spårbarhet

Vyerna hänvisar till [designdokumentet och prototypen](05-design/README.md).

| User story | Use case | Vy-ID | GitHub-issue | Prioritet |
|---|---|---|---|---|
| US-1.1 | UC-02 | V02 | [#4](https://github.com/Elaha100/kappahl-secondhand/issues/4) | Must |
| US-1.2 | UC-02 | V02 | [#5](https://github.com/Elaha100/kappahl-secondhand/issues/5) | Must |
| US-1.3 | UC-03 | V03 | [#6](https://github.com/Elaha100/kappahl-secondhand/issues/6) | Must |
| US-1.4 | UC-03 | V04 | [#7](https://github.com/Elaha100/kappahl-secondhand/issues/7) | Must |
| US-1.5 | UC-03 | V04, V02 | [#8](https://github.com/Elaha100/kappahl-secondhand/issues/8) | Must |
| US-1.6 | UC-04 | V04 | [#9](https://github.com/Elaha100/kappahl-secondhand/issues/9) | Must |
| US-1.7 | UC-04 | V05 | [#10](https://github.com/Elaha100/kappahl-secondhand/issues/10) | Must |
| US-1.8 | UC-04 | V04 | [#11](https://github.com/Elaha100/kappahl-secondhand/issues/11) | Must |
| US-1.9 | UC-04 | V05 | [#24](https://github.com/Elaha100/kappahl-secondhand/issues/24) | Should |
| US-2.1 | UC-05 | V08 | [#12](https://github.com/Elaha100/kappahl-secondhand/issues/12) | Should |
| US-2.2 | UC-05 | V08 | [#13](https://github.com/Elaha100/kappahl-secondhand/issues/13) | Must |
| US-2.3 | UC-06 | V06 | [#14](https://github.com/Elaha100/kappahl-secondhand/issues/14) | Must |
| US-2.4 | UC-06 | V07 | [#15](https://github.com/Elaha100/kappahl-secondhand/issues/15) | Must |
| US-3.1 | UC-01 | V01 | [#16](https://github.com/Elaha100/kappahl-secondhand/issues/16) | Must |
| US-3.2 | UC-07 | V09 | [#17](https://github.com/Elaha100/kappahl-secondhand/issues/17) | Must |
| US-3.3 | UC-08 | V10 | [#18](https://github.com/Elaha100/kappahl-secondhand/issues/18) | Should |

### Spårbarhet för missbruksberättelser

| ID | Use case | GitHub-issue | Prioritet |
|---|---|---|---|
| MB-1 | UC-03, UC-04 | [#19](https://github.com/Elaha100/kappahl-secondhand/issues/19) | Must |
| MB-2 | UC-04 | [#20](https://github.com/Elaha100/kappahl-secondhand/issues/20) | Must |
| MB-3 | UC-03 | [#21](https://github.com/Elaha100/kappahl-secondhand/issues/21) | Must |
| MB-4 | UC-05, UC-06, UC-07, UC-08 | [#22](https://github.com/Elaha100/kappahl-secondhand/issues/22) | Must |
| MB-5 | UC-01 | [#23](https://github.com/Elaha100/kappahl-secondhand/issues/23) | Should |

## Designbeslut

- Fem misslyckade inloggningsförsök är ett eget
  säkerhetsbeslut för att uppfylla VG-kravet.
  Spärrtiden är planerad till 15 minuter enligt den tekniska planen. Funktionen är Should och ett planerat VG-tillägg.
- Samma dag avser samma kalenderdag enligt svensk tid.
- Newbie har fördefinierade barnstorlekar i centimeter. Storlekar anges inte som fri text.
- Vid rättning används prisreglerna från registreringstillfället.
- Genomsnittlig tid på hängaren räknas från registrering till försäljning, återvinning eller dagens datum beroende på plaggets status, enligt definitionen i V06. Felregistrerade plagg utesluts. Återvunna plagg räknas som osålda i försäljningsstatistiken.

## Kvarstående öppna detaljer

- Hur en tidigare manuell prisjustering hanteras efter en rättelse behöver förtydligas.
- Vem som bekräftar återvinning vid butiksstängning behöver fastställas.

## Sammanfattning

User stories och missbruksberättelser fungerar
som underlag för projektplaneringen, prototypen,
implementeringen och testningen.

Prioriteringen fokuserar på kundens bekräftade
behov, säkerhet och en fungerande första version
utan onödiga funktioner.

## Underlag

- 01-foretaget.md
- 02-kundfragor.md
- 03-use-cases.md
- Kundens svar i Learnpoint.
