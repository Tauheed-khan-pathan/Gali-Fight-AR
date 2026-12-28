# Gali Fight AR — UI Design System (28 Dec 2026)

Research: BGMI/PUBG Mobile, Free Fire, COD Mobile lobby/HUD patterns;
Light Wars AR (LANDSCAPE — Tauheed ke 28 Dec 2026 screenshots); mobile game UI/UX guides.

## Orientation: LANDSCAPE (locked)
28 Dec 2026 ko Tauheed ne Light Wars AR ke screenshots diye — game
LANDSCAPE hai, portrait hamari galti thi. Lobby: top navigation,
beech me badi gun, neeche-right bada PLAY. HUD: AIM baayein circle,
TAG daayein circle, health baayein, ammo daayein. ProjectSettings:
defaultScreenOrientation 3 (LandscapeLeft), portrait autorotate off,
Canvas reference 1920x1080.

## Colour system — ek rang, ek matlab
- Background: #070A14 (deep navy, pure black nahi)
- Card/panel: #0D1221, button dark: #141C30
- Primary action (CREATE ROOM, FIRE): #EB2933 red — sirf sabse bada kaam
- Info/links/room code: #22D4EE cyan — sajawat ke liye nahi
- Reward/coins: #F9B82E gold — sirf inaam
- Muted text: #949EC2, main text: white
Rainbow nahi. Har screen par yahi palette.

## Typography
- Ek font family, 3 size: Title 96, Heading/Label 44-56 bold,
  Body 36-42. Isse zyada size nahi.
- Bold headings/labels: letter-spacing +4, ALL CAPS chhote labels par.
- Body text normal case, chhota aur saaf English. Lambe paragraph nahi.
- Numbers (score/timer/ammo) bade bold, ek jagah fix.

## Buttons & layout
- Home: ek sabse bada primary button, baaki chhote. 10 barabar
  button kabhi nahi.
- Touch target kam se kam 110px (1080x1920 reference), beech me gap.
- Bottom navigation anguthe ke paas; side me buttonon ki bheed nahi.
- Har tap par turant feedback: rang badle + awaaz.
- Input box dark (#141C30), safed dabba nahi.
- HUD: sirf timer/score/health/ammo kinaron par, beech khaali
  (crosshair ke liye). Camera view 85% se zyada khula.

## Copy rules
- Chhota, saaf English. "CREATE ROOM", "JOIN ROOM", "START MATCH".
- Status ek line me: kya hua, ab kya karna hai.
- Galti ka message bhi ek line, ilzaam nahi.

## AAA redesign v1.8 (29 Dec 2026, Tauheed screenshots ke baad)
- Splash/loading screen (GF logo, title, progress bar, fade).
- Rounded premium surfaces (procedural sprite), button shadow+shine,
  gol TAG button, AIM ring, HUD chips (timer/score/ammo/KD/health/mode).
- Overlap fixes: version label neeche-baayein, ammo pause se alag,
  coins chip, lobby title top-nav se neeche, modes cards chhote+spacing,
  daily reward 7-day streak cards.
- Gun: gunmetal body, silver rail/barrel, cyan energy core, red accent,
  magazine, sight dot, stock (SceneBuilder + showcase ek jaisa).
- Menu music: original code-synthesized loop, volume settings se.
