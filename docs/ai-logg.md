
# AI-logg – Del A

## Användning av AI

Under arbetet med Del A har jag använt Claude och ChatGPT som hjälpmedel för dokumentation, struktur, formuleringar, design, teknisk planering och vägledning i GitHub.

Jag har utgått från mina egna kundfrågor, kundens svar och uppgiftens instruktioner vid planeringen av lösningen.

## Dokumentation

AI har hjälpt mig att ta fram och bearbeta utkast till följande filer:

- `01-foretaget.md` – företagsbeskrivning, intressenter, personas och avgränsningar.
- `02-kundfragor.md` – struktur och dokumentation av kundfrågor, kundsvar och deras påverkan på lösningen.
- `03-use-cases.md` – struktur, användningsfall, alternativa flöden och felhantering.
- `04-user-stories.md` – user stories, acceptanskriterier, missbruksberättelser, MoSCoW och spårbarhet.
- `05-design/README.md` – dokumentation av design, bildlänkar och designmotiveringar.
- `06-teknisk-plan.md` – systemarkitektur, datamodell, API-endpoints, behörigheter och testplanering.
- `README.md` – projektbeskrivning, struktur och länkar.
- `board/README.md` – dokumentation av projektets olika vyer.

Jag har själv tagit fram mina kundfrågor och arbetat med att föra in kundens svar i lösningen. AI har hjälpt mig att formulera och strukturera innehållet utifrån dessa krav.

## Skisser, wireframes och klickbar prototyp

Claude har använts för att ta fram skissförslag, wireframes och den klickbara prototypen. Jag har även gjort handritade skisser utifrån designarbetet.

Jag har arbetat med designvalen utifrån kundens behov, exempelvis:

- Tre tydliga knappar för plaggets skick.
- En tydlig presentation av prisberäkningen.
- Möjligheten att spara och registrera nästa plagg.
- Visning av plaggets unika nummer efter registrering.

Claude har hjälpt till att visualisera lösningen och anpassa prototypen efter kundsvaren och lärarens feedback.

## GitHub och projektplanering

ChatGPT har gett mig stegvis vägledning i hur jag använder GitHub och GitHub Projects samt hjälpt till med utkast till beskrivningar av issues.

Jag har själv arbetat i GitHub med att:

- Skapa och strukturera repositoryt.
- Skapa epics, user stories, missbruksberättelser och tasks.
- Konfigurera projektfält, iterationer och milestones.
- Koppla issues till rätt epic och projekt.
- Uppdatera prioriteringar och status.
- Ladda upp dokumentation, skisser och wireframes.
- Ta och ladda upp skärmbilder av projektets fyra vyer.
- Genomföra och spara ändringar genom commits.

## Komplettering efter lärarfeedback – 16 december 2026

Efter återkopplingen från Nemo har jag fortsatt arbetet med Del A med stöd av ChatGPT och Claude.

AI har hjälpt mig att tolka återkopplingen, identifiera vilka delar som behövde ändras och ta fram uppdaterade dokumentationsutkast.

Jag har genomfört följande ändringar i GitHub:

- Uppdaterat MoSCoW-prioriteringen.
- Kompletterat spårbarhetstabellen med issue-nummer och vy-ID.
- Laddat upp de saknade skisserna.
- Kompletterat fyra saknade wireframes med hjälp av Claude.
- Uppdaterat dokumentationen och bildlänkarna.
- Rättat missbruksberättelsernas numrering med hjälp av Claude.
- Förtydligat definitionen av tid på hängaren.
- Tagit bort redan besvarade öppna frågor.
- Gjort GitHub Project publikt.
- Dokumenterat justeringarna i Del A-milestonen.
- Uppdaterat skärmbilderna för Board, Table, Roadmap och Must.

## Eget ansvar och lärande

AI har varit ett stöd under planeringen och dokumentationen, men jag ansvarar för innehållet, projektets krav och de val som gjorts.

Jag behöver kunna förklara lösningens funktioner, designval, tekniska struktur, behörigheter och prioriteringar muntligt.

Jag kommer att fortsätta dokumentera användningen av AI under Del B, inklusive kodgenerering, felsökning, testning och eventuella ändringar av lösningen.

## Del B - Inloggning och säkerhet

ChatGPT gav kodutkast till Program.cs, AuthController.cs,
DemoUserSeeder.cs, AuthTests.cs och CI-konfigurationen.
Jag lade in koden via terminalen och genomförde manuella
inloggningstester för samtliga roller samt kontrollerade
MB-4 och MB-5. Jag körde även de automatiserade testerna,
som lokalt gav 8 godkända och 0 misslyckade tester.

## Del B – Implementation, testning och driftsättning

ChatGPT har använts som stöd för kodgenerering, tekniska förklaringar, felsökning, testfall och stegvisa terminalkommandon.

AI har hjälpt till att ta fram kod för domänmodellen, databaslagret, API-controllers, React-gränssnittet, prisreglerna, statistiken, behörigheterna och integrationstesterna.

Jag har genomfört ändringarna i VS Code och PowerShell, kört tester, granskat resultat, provat användarflöden och arbetat med Git-branchar, commits och pull requests.

ChatGPT har även hjälpt mig att konfigurera Docker, GitHub Actions, Render och Neon. Vid den första publiceringen uppstod ett fel i databasanslutningens format. Med stöd av AI analyserade jag loggarna, korrigerade anslutningen och genomförde en lyckad publicering.

Jag verifierade den publicerade inloggningen och körde åtta API-kontroller för att kontrollera tillgänglighet och rollbaserade behörigheter. Samtliga gav förväntat resultat.

AI har också använts för att formulera dokumentation och tolka testresultaten. Jag ansvarar för att dokumentationen överensstämmer med vad som faktiskt genomförts och för att kunna förklara lösningen vid examinationen.
