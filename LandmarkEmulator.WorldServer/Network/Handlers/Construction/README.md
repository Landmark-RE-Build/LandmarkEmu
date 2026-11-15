# Network/Handlers/Construction

Packet handlers of the **Construction** module (its game code is in `Game/Construction/`); rewrite step M4 created the
folder and the Phase 4 module lanes moved the module's handlers in. The family list in `../README.md` (generated from
the handler attributes) names every family whose handler class or part file is here.

What goes here (docs/refactor-plan.md, "Handlers"):

- one `<Family>Handler.cs` per packet family this module owns, `public static class <Family>Handler`, in the one flat
  namespace of all handlers, `LandmarkEmulator.WorldServer.Network.Handlers` (the folder is not part of the namespace);
  big families split by concern (`<Family>Handler.<Concern>.cs`), and a sub this module owns in another module's family
  in a part file of that family's class, `<Family>Handler.<Module>.cs` (`Social/CommandHandler.Social.cs`);
- one method per client message, named after the message without its family prefix and `Request` / `Packet` suffix,
  taking the typed model from `LandmarkEmulator.Protocol`;
- handlers stay thin: they branch only on the message's own fields, call exactly one system method in
  `Game/Construction/` with `session.Player` and typed values and may send the direct reply built from its result. No
  loops over players, no database access, no packet reader, no raw byte arrays; game rules live in the system, never
  here.

The folder name is the module name used everywhere (`Game/Construction`, `Network/Handlers/Construction`), so one
system's code is found under the same name in each place.
