
# 02 – Kundfrågor

## Inledning

För att förstå kundens behov har jag tagit del av tidigare
kundsvar och ställt tio kompletterande frågor. Frågorna
handlar om användarvänlighet, prisregler, felhantering,
säkerhet och statistik.

## Fråga 1 – Avbrott vid registrering

**Fråga:** Om personalen blir avbruten mitt i en inlämning av
flera plagg, ska de kunna fortsätta registreringen vid ett
senare tillfälle?

**Kundens svar:** Ja. Registrerade plagg sparas och personalen
kan lägga till fler plagg på samma inlämning senare samma dag.

**Påverkan på lösningen:** Systemet behöver spara varje plagg
direkt och göra det möjligt att fortsätta en befintlig
inlämning under samma dag.

## Fråga 2 – Storlekar

**Fråga:** Ska personalen välja storlek från en färdig lista
eller kunna skriva in storleken själva?

**Kundens svar:** Storleken väljs från en färdig lista.
XS–XXL för Kappahl och barnstorlekar i cm för Newbie.
Ingen fritext.

**Påverkan på lösningen:** Registreringsformuläret får en
storlekslista som anpassas efter valt varumärke. Det minskar
risken för felaktiga registreringar.

## Fråga 3 – Dubbelregistrering

**Fråga:** Vad ska hända om personalen av misstag registrerar
samma plagg två gånger? Ska det gå att ta bort den felaktiga
registreringen?

**Kundens svar:** Plagget markeras som Felregistrerad och
personalen anger varför. Ingenting raderas, men plagget
räknas inte med i statistiken.

**Påverkan på lösningen:** En särskild status för
felregistrerade plagg införs. Systemet sparar motiveringen
och historiken utan att påverka statistiken.

## Fråga 4 – Grundpriser och avrundning

**Fråga:** Vilka grundpriser ska de olika plaggkategorierna
ha från början, och ska prisförslagen avrundas till hela kronor?

**Kundens svar:**

| Kategori | Grundpris |
|---|---:|
| Överdelar | 80 kr |
| Byxor | 120 kr |
| Klänningar och kjolar | 150 kr |
| Ytterplagg | 300 kr |
| Barnplagg (Newbie) | 60 kr |

Samordnaren kan ändra grundpriserna. Prisförslagen avrundas
till hela kronor.

**Påverkan på lösningen:** Grundpriserna läggs in i databasen.
Systemet beräknar automatiskt prisförslaget utifrån kategori
och skick samt avrundar det till hela kronor.

## Fråga 5 – Upprepade prisjusteringar

**Fråga:** Om personalen justerar priset flera gånger på samma
plagg, ska gränsen på 20 procent alltid utgå från det
ursprungliga prisförslaget?

**Kundens svar:** Ja. Gränsen på ±20 procent räknas alltid
från det ursprungliga prisförslaget. Varje justering kräver
en motivering.

**Påverkan på lösningen:** Det ursprungliga prisförslaget
sparas och används vid validering av varje prisjustering.
Det förhindrar att personalen kringgår prisgränsen genom
upprepade ändringar.

## Fråga 6 – Historiska prisregler

**Fråga:** Om personalen rättar ett plaggs skick efter att
prisreglerna har ändrats, ska priset räknas om enligt de
ursprungliga eller de nya reglerna?

**Kundens svar:** Priset räknas om enligt reglerna som
gällde när plagget registrerades. Nya regler gäller endast
nya plagg.

**Påverkan på lösningen:** Systemet behöver bevara historiska
prisregler så att tidigare registrerade plagg kan prissättas
korrekt även efter regeländringar.

## Fråga 7 – Felaktig återvinning

**Fråga:** Om ett plagg av misstag markeras som skickat till
återvinning, ska personalen kunna ångra detta?

**Kundens svar:** Ja, samma dag. Systemet sparar vem som
ångrade handlingen och när.

**Påverkan på lösningen:** En ångrafunktion införs med en
tidsbegränsning till samma dag. Ändringen dokumenteras
i systemets historik.

## Fråga 8 – Inaktivering av kategorier

**Fråga:** Om en plaggkategori inte längre används, ska
samordnaren kunna inaktivera den samtidigt som tidigare
registrerade plagg behåller sin kategori?

**Kundens svar:** Ja. En inaktiverad kategori kan inte
väljas för nya plagg, men tidigare registrerade plagg
behåller kategorin och finns kvar i statistiken.

**Påverkan på lösningen:** Kategorier inaktiveras istället
för att raderas. Det bevarar historiken och förhindrar
att gamla registreringar förlorar information.

## Fråga 9 – Inaktivering av butiker

**Fråga:** Vad ska hända med registrerade plagg och deras
historik om en butik stängs eller inaktiveras?

**Kundens svar:** Administratören inaktiverar butiken.
Nya registreringar stoppas och osålda plagg skickas till
återvinning. Plagg och historik bevaras och samordnaren
kan fortfarande se dem.

**Påverkan på lösningen:** Systemet behöver kunna inaktivera
butiker, förhindra nya registreringar och hantera kvarvarande
osålda plagg utan att radera historiken.

## Fråga 10 – Uppföljning av försäljningsmål

**Fråga:** När målet att sälja 50 procent av plaggen inom
30 dagar följs upp, ska plagg som ännu inte varit
registrerade i 30 dagar räknas med?

**Kundens svar:** Nej. Endast plagg som registrerades för
minst 30 dagar sedan räknas med.

**Påverkan på lösningen:** Statistiken ska baseras på giltiga
registreringar som är minst 30 dagar gamla. Av dessa räknas
andelen som såldes inom 30 dagar från registreringen.
Det ger en mer rättvisande uppföljning av försäljningsmålet.

## Tidigare bekräftade kundkrav

Kundens svar till Hager och Riana gäller också för
detta projekt.

- Butikspersonal får endast se och hantera sin egen butiks plagg.
- Samordnaren får se alla butikernas plagg och statistik,
  men får inte ändra enskilda plagg.
- Administratören hanterar butiker och användare,
  men får inte se plagg eller statistik.
- Registreringen ska ta under en minut per plagg.
- Varje plagg får ett eget plaggnummer.
- Endast varumärkena Kappahl och Newbie accepteras.
- Skick A har faktor 1,0, B har faktor 0,7 och C har faktor 0,4.
- Plagg i sämre skick än C tas inte emot.
- Osålda plagg efter 60 dagar hanteras genom en
  återvinningslista och manuell bekräftelse.
- En felaktig försäljningsmarkering får ångras samma dag.
- Priset på ett sålt plagg får inte ändras.
- Ändringar ska dokumenteras med vem, vad och när.
- Återvunna plagg räknas som osålda i statistiken.
- Kunders namn och kontaktuppgifter ska inte sparas.
- Webbshop, kassaintegration och betalningar ingår inte.

## Sammanfattning

Kundsvaren har förtydligat hur registrering, prissättning,
felhantering och statistik ska fungera. Lösningen behöver
framför allt vara snabb att använda, ha tydliga affärsregler
och bevara historik.

Kundkraven används som grund för kommande use cases,
user stories, design, teknisk plan och tester.

## Källa

Learnpoint – Inlämningsuppgift 1, Case: Kappahl.

- Kundsvar till Hager, 7 december 2026.
- Kundsvar till Riana, 11 december 2026.
- Kundsvar till Elaha, 15 december 2026.
