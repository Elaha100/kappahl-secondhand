# 03 – Use cases

## Inledning

Följande use cases beskriver hur butikspersonal, samordnare
och administratörer använder systemet. De bygger på
kundens behov och svaren på kundfrågorna.

## Use case-diagram

```mermaid
flowchart LR
    BP[Butikspersonal]
    S[Samordnare]
    A[Administratör]

    subgraph System[Second Hand Manager]
        UC01([UC-01 Logga in])
        UC02([UC-02 Registrera inlämning och plagg])
        UC03([UC-03 Söka, rätta och prisjustera plagg])
        UC04([UC-04 Hantera plaggstatus])
        UC05([UC-05 Hantera kategorier och prisregler])
        UC06([UC-06 Följa upp plagg och statistik])
        UC07([UC-07 Hantera användarkonton])
        UC08([UC-08 Hantera butiker])
    end

    BP --- UC01
    BP --- UC02
    BP --- UC03
    BP --- UC04

    S --- UC01
    S --- UC05
    S --- UC06

    A --- UC01
    A --- UC07
    A --- UC08
```

## UC-01 – Logga in

**Aktör:** Butikspersonal, samordnare och administratör.

**Syfte:** Ge användaren säker åtkomst till rätt funktioner.

**Förvillkor:**
- Användaren har ett registrerat och aktivt konto.

**Huvudflöde:**

1. Användaren öppnar inloggningssidan.
2. Användaren anger sina inloggningsuppgifter.
3. Systemet kontrollerar uppgifterna.
4. Systemet identifierar användarens roll.
5. Användaren skickas till rätt startsida.

**Alternativa flöden:**
- Användaren loggar ut och återgår till inloggningssidan.

**Felflöden:**
- Felaktiga inloggningsuppgifter nekas.
- Inaktiverade konton får inte logga in.
- Efter fem misslyckade inloggningsförsök spärras
  ytterligare försök tillfälligt i 15 minuter
  (MB-5, Should, planerat VG-tillägg).

**Resultat:** Användaren får endast tillgång till funktioner
och information som tillhör den egna behörigheten.

---

## UC-02 – Registrera inlämning och plagg

**Aktör:** Butikspersonal.

**Syfte:** Registrera second hand-plagg snabbt och enhetligt.

**Förvillkor:**
- Personalen är inloggad.
- Personalen tillhör en aktiv butik.

**Huvudflöde:**

1. Personalen skapar en ny inlämning.
2. Personalen väljer varumärke: Kappahl eller Newbie.
3. Personalen väljer kategori och storlek från en
   fördefinierad lista: Kappahl XS–XXL eller Newbie
   i centimeter. Fri text används inte.
4. Personalen bedömer plaggets skick som A, B eller C.
5. Systemet hämtar kategorins grundpris.
6. Systemet multiplicerar grundpriset med skickfaktorn.
7. Prisförslaget avrundas till hela kronor.
8. Personalen kontrollerar uppgifterna och sparar plagget.
9. Systemet skapar ett plaggnummer och sparar registreringen.
10. Plaggnumret visas så att personalen kan skriva det
    på prislappen.

**Alternativa flöden:**
- Personalen registrerar flera plagg inom samma inlämning.
- Personalen återupptar en tidigare inlämning samma dag.
- Personalen justerar priset inom ±20 % av det
  ursprungliga prisförslaget och anger en motivering.
- Plagg i sämre skick än C tas inte emot.

**Felflöden:**
- Obligatoriska uppgifter saknas.
- Storleken är inte giltig för valt varumärke.
- Kategorin är inaktiverad.
- Butiken är inaktiverad.
- Prisjusteringen överskrider tillåten gräns.
- Motivering saknas vid prisjustering.

**Resultat:** Plagget är registrerat med plaggnummer,
pris, skick, registreringsdatum och butikstillhörighet.

---

## UC-03 – Söka, rätta och prisjustera plagg

**Aktör:** Butikspersonal.

**Syfte:** Hitta plagg och rätta felaktiga uppgifter.

**Förvillkor:**
- Personalen är inloggad.
- Plagget tillhör personalens egen butik.

**Huvudflöde:**

1. Personalen öppnar butikens plagglistevy.
2. Personalen söker efter ett plagg via plaggnummer.
3. Systemet visar plaggets uppgifter.
4. Personalen väljer att redigera plagget.
5. Personalen rättar skick, kategori eller storlek.
6. Systemet räknar vid behov om prisförslaget med
   prisreglerna som gällde vid registreringen.
7. Personalen sparar ändringen.
8. Systemet dokumenterar vem som ändrade vad och när.

**Alternativa flöden:**
- Om prislappen saknas kan personalen söka efter
  varumärke, storlek och kategori.
- Personalen kan se ett plagg utan att ändra det.
- Personalen justerar priset på ett tillåtet plagg
  och anger en motivering.

**Felflöden:**
- Plagget finns inte.
- Personalen försöker komma åt en annan butiks plagg.
- Personalen försöker ändra ett sålt plagg.
- Prisjusteringen överskrider ±20 % av det ursprungliga
  prisförslaget.
- Motivering saknas vid prisjustering.

**Resultat:** Tillåtna ändringar sparas och kan följas
upp i historiken.

---

## UC-04 – Hantera plaggstatus

**Aktör:** Butikspersonal.

**Syfte:** Hantera försäljning, återvinning och felregistrering
utan att förlora historik.

**Förvillkor:**
- Personalen är inloggad.
- Plagget tillhör personalens egen butik.

**Huvudflöde:**

1. Personalen söker fram ett plagg.
2. Personalen kontrollerar plaggets uppgifter.
3. Personalen markerar plagget som Sålt.
4. Systemet sparar försäljningsdatum och status.
5. Systemet förhindrar prisändringar medan plagget är sålt.
6. Ändringen dokumenteras i historiken.

**Alternativa flöden:**
- Personalen öppnar listan över osålda plagg som
  varit registrerade i minst 60 dagar.
- Personalen bekräftar att ett plagg skickats till
  återvinning.
- En dubbelregistrering markeras som Felregistrerad
  med en motivering.
- En felaktig försäljningsmarkering kan ångras samma dag
  (US-1.6, Must).
- En felaktig återvinningsmarkering kan ångras samma dag
  (US-1.9, Should).
- Felregistrerade plagg bevaras men räknas inte
  med i statistiken.

**Felflöden:**
- Personalen försöker ändra status på en annan
  butiks plagg.
- Personalen försöker ångra en försäljning efter
  tillåten tidsgräns.
- Om US-1.9 implementeras nekas även försök att ångra
  återvinning efter tillåten tidsgräns.
- Motivering saknas vid felregistrering.
- Personalen försöker registrera en otillåten
  statusändring.

**Resultat:** Plaggets status och historik är uppdaterade
och statistiken bygger på giltiga registreringar.

---

## UC-05 – Hantera kategorier och prisregler

**Aktör:** Samordnare.

**Syfte:** Säkerställa enhetlig prissättning i alla butiker.

**Förvillkor:**
- Samordnaren är inloggad.

**Huvudflöde:**

1. Samordnaren öppnar vyn för kategorier och prisregler.
2. Systemet visar befintliga kategorier och grundpriser.
3. Samordnaren väljer en kategori.
4. Samordnaren anger ett nytt grundpris.
5. Systemet validerar och sparar den nya prisregeln.
6. Den nya prisregeln används för framtida registreringar.
7. Tidigare registrerade plagg behåller sina prisregler.
8. Ändringen dokumenteras i historiken.

**Alternativa flöden:**
- Samordnaren skapar en ny kategori (US-2.1, Should).
- Samordnaren inaktiverar en kategori (US-2.1, Should).
- Tidigare registrerade plagg behåller sin kategori
  och finns kvar i statistiken.

**Felflöden:**
- Grundpriset är ogiltigt.
- Obligatoriska uppgifter saknas.
- En användare utan rätt behörighet försöker
  ändra prisregler eller kategorier.

**Resultat:** Alla butiker använder gemensamma och
aktuella prisregler vid nya registreringar.

---

## UC-06 – Följa upp plagg och statistik

**Aktör:** Samordnare.

**Syfte:** Ge huvudkontoret en överblick över
second hand-verksamheten.

**Förvillkor:**
- Samordnaren är inloggad.

**Huvudflöde:**

1. Samordnaren öppnar statistikvyn.
2. Systemet hämtar information från samtliga butiker.
3. Systemet visar antal inlämnade plagg per butik.
4. Systemet visar andelen sålda plagg.
5. Systemet visar genomsnittlig tid på hängaren.
6. Systemet visar hur stor andel av plaggen som
   sålts inom 30 dagar.
7. Samordnaren jämför resultatet med målet på 50 %.

**Alternativa flöden:**
- Samordnaren granskar en enskild butiks plagg.
- Samordnaren granskar prisjusteringar och motiveringar.
- Samordnaren granskar historik från inaktiverade butiker.

**Regler för statistik:**
- Tid på hängaren räknas från registreringsdatum till
  försäljningsdatum för sålda plagg, återvinningsdatum
  för återvunna plagg och dagens datum för tillgängliga plagg.
- Genomsnittet per butik är summan av antalet dagar för
  giltiga plagg dividerad med antalet giltiga plagg.
- Återvunna plagg räknas som osålda i försäljningsstatistiken.
- Felregistrerade plagg räknas inte med.
- Endast giltiga plagg som registrerades för minst
  30 dagar sedan ingår i uppföljningen av 30-dagarsmålet.

**Felflöden:**
- Systemet saknar tillräckligt underlag för ett mätvärde.
  Då visas ett tydligt meddelande.
- En användare utan behörighet försöker se
  samordnarens statistik.
- Samordnaren försöker ändra ett enskilt plagg.

**Resultat:** Samordnaren kan följa upp verksamheten
och identifiera förbättringsområden.

---

## UC-07 – Hantera användarkonton

**Aktör:** Administratör.

**Syfte:** Säkerställa att rätt användare har rätt behörighet.

**Förvillkor:**
- Administratören är inloggad.

**Huvudflöde:**

1. Administratören öppnar användarhanteringen.
2. Administratören väljer att skapa ett konto.
3. Administratören fyller i användaruppgifter.
4. Administratören tilldelar en användarroll.
5. Butikspersonal kopplas till en butik.
6. Systemet validerar uppgifterna.
7. Kontot sparas.

**Alternativa flöden:**
- Administratören uppdaterar ett användarkonto.
- Administratören inaktiverar ett konto när en
  anställd slutar.
- Tidigare registrerade plagg och historik bevaras.

**Felflöden:**
- Obligatoriska uppgifter saknas.
- Användarkontot finns redan.
- Butikspersonal saknar giltig butikstillhörighet.
- En användare utan administratörsbehörighet försöker
  hantera konton.

**Resultat:** Användarkonton och behörigheter kan hanteras
utan att historisk information försvinner.

---

## UC-08 – Hantera butiker

**Prioritering:** Should (US-3.3). Befintliga butiker finns
i testdata så att huvudflödet och användarhanteringen
fungerar även om butikshanteringen skjuts upp.

**Aktör:** Administratör.

**Syfte:** Hantera vilka butiker som använder systemet.

**Förvillkor:**
- Administratören är inloggad.

**Huvudflöde:**

1. Administratören öppnar butikshanteringen.
2. Systemet visar befintliga butiker.
3. Administratören väljer att skapa en ny butik.
4. Administratören fyller i butikens uppgifter.
5. Systemet validerar och sparar butiken.
6. Butiken blir tillgänglig för koppling till användarkonton.

**Alternativa flöden:**
- Administratören uppdaterar en butiks uppgifter.
- Administratören inaktiverar en butik.
- Systemet stoppar nya plaggregistreringar i den butiken.
- Kvarvarande osålda plagg hanteras för återvinning.
- Plagg och historik bevaras och är fortfarande
  tillgängliga för samordnaren.

**Felflöden:**
- Obligatoriska butiksuppgifter saknas.
- En användare utan rätt behörighet försöker
  hantera butiker.
- Personalen försöker registrera plagg i en
  inaktiverad butik.
- Administratören försöker komma åt plagg eller statistik.

**Resultat:** Butiker kan hanteras utan att viktig
information eller historik försvinner.

---

## Säkerhet och behörighet

Behörighetskontroller ska genomföras i backend.
Det räcker inte att endast dölja otillåtna funktioner
i användargränssnittet.

- Butikspersonal får endast hantera den egna butikens plagg.
- Samordnaren får läsa plagg och statistik från alla
  butiker samt hantera kategorier och prisregler.
- Administratören får hantera butiker och användare,
  men inte se plagg eller statistik.
- Otillåtna handlingar ska nekas.
- Viktiga ändringar ska dokumenteras med vem, vad och när.

## Designbeslut

- Tak på fem misslyckade inloggningsförsök med en planerad
  spärrtid på 15 minuter är ett extra säkerhetstillägg
  (MB-5, Should, planerat VG-tillägg).
- Inga plagg ska raderas permanent.
- Samma dag tolkas som samma kalenderdag enligt svensk tid.
- Kappahl använder fördefinierade storlekar XS–XXL och
  Newbie fördefinierade barnstorlekar i centimeter.
  Storlek anges inte som fri text.
- Genomsnittlig tid på hängaren beräknas enligt UC-06,
  US-2.3 och punkt 12 i den tekniska planen.
- Must-funktioner byggs först. Should-funktioner följer
  prioriteringen i [04-user-stories.md](04-user-stories.md).

## Kvarstående öppna detaljer

- Det behöver förtydligas vem som bekräftar återvinning
  när en butik inaktiveras.
- Hantering av tidigare prisjusteringar vid en rättelse
  av skick eller kategori behöver förtydligas.

## Sammanfattning

Use casen täcker systemets tre användarroller och
kundens huvudsakliga behov. De beskriver både normala
arbetsflöden och situationer där fel eller otillåtna
handlingar kan uppstå.

De används som grund för user stories, acceptanskriterier,
design, implementation och testning.

## Underlag

- 01-foretaget.md
- 02-kundfragor.md
- Learnpoint – Inlämningsuppgift 1, Case: Kappahl.
