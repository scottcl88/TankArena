# M5 small-group playtest

**Deferred by the project owner on 2026-09-29 while M6 practice experiments proceed.** Keep this checklist for when multiple machines and testers are available.

## Purpose

Test whether a complete TankArena match is understandable and fun for players on separate machines. The automated eight-client capacity check and same-machine local-IP checks do not replace this session. Include a player unfamiliar with the game's inspirations if possible. A group of roughly 5–10 people across sessions is useful; the current server permits at most eight clients at once.

## Before players arrive

- Every machine needs the same project build, Godot .NET 4.7.2, and .NET SDK 10.0.401. Run the pinned restore/build/gameplay checks on the host and confirm the game opens on each client. Protocol 14 intentionally rejects older builds.
- Keep the test on a trusted local network. On the host, run `ipconfig` and note the active LAN IPv4 address. Do not use the host's `127.0.0.1` address on another machine.
- Start a dedicated server in one PowerShell window from the project folder, replacing the example address with the host's actual IPv4 address:

  ```powershell
  powershell -ExecutionPolicy Bypass -File .\Network-TankArena.ps1 -Server -BindAddress 192.168.0.43
  ```

- On each playing machine, including the host if desired, use a separate PowerShell window and the same address:

  ```powershell
  powershell -ExecutionPolicy Bypass -File .\Network-TankArena.ps1 -Join 192.168.0.43
  ```

- The default is UDP port 28740. If Windows asks about network access, allow it only for the intended private network according to the host's preference. The project does not change firewall rules. Avoid public port forwarding for this test. Stop the server with Ctrl+C afterward.

## Session sequence

1. Let one player join alone. Observe whether the filler bot makes the first minute worthwhile.
2. Add a second player. Check that the bot yields, both tanks and radar markers are visible, and names/scores agree across screens.
3. Play at least one ordinary round. Include a bank shot, a protected spawn contact, a death and respawn, and an eight-second result break if they occur naturally. Do not interrupt play just to force every case.
4. Let a player leave and rejoin. Check that the remaining players continue and the returning player enters the current round.
5. Add more players if available, staying at or below eight simultaneous clients. Play another round and note any crowding, hard-to-read effects, audio masking, or unstable motion.

## What to record

Ask players **before explaining the UI**: What is the goal? How do you know who won? What caused your last death? Did you notice a ricochet or protected hit? Would you play another round? What three words describe this game? Record their words, not only a pass/fail judgment. Separately note player count, machines, wired/Wi-Fi connection, major stutter/disconnects, and any sound or visibility problems. Keep `.godot` logs from affected machines when diagnosing a failure; redact private addresses before sharing them publicly.

M5 remains open until the owner reviews a real cross-machine and small-group session. A same-machine test using the host's LAN address proves binding and joining that address on that machine, but does not establish firewall traversal, behavior between devices, or fresh-player clarity.
