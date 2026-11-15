# Login, gateway and tunnel goldens (W3.8)

Recorded on the unchanged server code before the login server's and the gateway's models got both `Read` and `Write`
(rewrite step W3.8, commit A; docs/refactor-plan.md, "Packet models"). A structural commit leaves every file here
unchanged; `../README.md` has the format and how to re-record. Core files.

| Files | Test | What they record |
|---|---|---|
| `Models.txt` | `Packets/LoginGatewayGoldenTests` | every message, record and tunnel-data model of the login server and the gateway: a populated instance written (bytes, size), or a hand-made body read (the JSON of the model). |
| `ReceiveTables.txt` | the same | the receive tables of the login server (both login protocols) and the gateway: the model created for each client opcode. |
| `Gateway.hex` | the same | the gateway's own packets (its system lines and command list through the tunnel) and the CharacterSelectSessionResponse 0xF7 answers of the gateway and the world channel, whole packets. |
