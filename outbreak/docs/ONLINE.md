# Playing online

One device hosts the match and decides everything that happens in it. The others send what their hands do and see the result. All packets go through the game's own channel (`Scripts/Simulation/Net`), whatever carries them:

| | Unity version | Browser version |
|---|---|---|
| Same network | direct (UDP), found by itself | through the internet, see right |
| Internet | Unity Relay, Lobby | direct between browsers (WebRTC); PeerJS introduces them to each other |
| Needs | a free Unity Cloud project | nothing |
| Friends, invitations | Unity Friends | friend codes of eight letters |
| Career | on the device and in Unity Cloud Save | in the browser |
| Leaderboards, reports | Unity Leaderboards, Moderation | none, and the screens say so |
| When the host leaves | same network: the next player takes over. Relay: the match ends | the next player takes over |

Without any of this the game plays alone, with bots, and over the local network. Whatever is not available is said on the screens; nothing pretends to work.

## Unity: switching it on

1. Create a project at <https://cloud.unity.com>. The free tier is enough to start.
2. In the dashboard switch on **Authentication** (anonymous sign-in), **Lobby**, **Relay**, **Friends**, **Cloud Save**, **Leaderboards** and **Moderation**.
3. Connect the project: *Edit > Project Settings > Services* in the editor, or set `OUTBREAK_CLOUD_PROJECT_ID` when building. This number is not a secret.
4. *Services > Deployment* in the editor: select the three boards in `Assets/OUTBREAK/Online` (escapes, rescues, infections) and deploy them.

**Credentials needed: none in the code.** Players sign in anonymously, and the project id is public by nature. Reports about players arrive in the Moderation part of the dashboard, where somebody has to read them.

This part compiles against the real packages, but **it has never talked to the real services**, because that needs a Unity account.

## Browser: what happens

- The page asks the public PeerJS server (`0.peerjs.com`) for a name such as `outbreak9-room-CODE`. Whoever types the code is introduced to that browser. From then on the browsers talk directly; the game does not go through the server.
- Public lobbies answer under one of eight fixed names. Quick play asks all eight. With many people playing at once that would become too few; a lobby server would then be the next step.
- **Direct connections show players' internet addresses to each other**, as with every peer-to-peer game. The start page says so.
- Some networks (offices, schools, some mobile providers) allow no direct connections. There is no relay for the browser version, so those players cannot join. A TURN server could be added in `play/src/net.js`; it costs money to run and has to be yours.
- Your friend code comes from a key made in your browser and kept there. Clearing the site's data means a new code and a new career.

## Voice

Voice is heard only where it would be heard in the building: it gets quieter with distance and is muffled by walls and closed doors. It goes to the host, who passes it on to those within earshot. **Nothing is recorded or stored**, on any device. Each player can switch the microphone off, use push to talk, mute, block and report.

*Creatures hear voices* is a rule of the match, off or on in the lobby's rules and shown to everyone. It uses only how loud you are, measured on your own device; what you say is not analysed.

## Who can cheat

The host's device is trusted, as in every game without a server of its own. Guests are not: the host limits how fast hands and heads can move, how far they reach, how often anything can be used and how much anyone can send. For ranked play or prizes the host would have to run on a server; `Outbreak.Simulation` has no engine in it and runs as a plain .NET program, as the test runner does.
