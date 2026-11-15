# UpdatePropInteractionState 0xFD (the L6 slice; files `L6-*`) goldens

Recorded on the unchanged server code before the story tools' prop states were sent through the family's model
(docs/packets/recipe.md, commit A). A structural commit leaves every file here unchanged; `../../README.md` has the
format and how to re-record. This README belongs to the Games lane (L6) and is kept with its files; `README.md`
describes the folder lane's (L3) files.

| Files | Test | What they record |
|---|---|---|
| `L6-World-Flush.hex` | `Packets/Games/StoryToolsPropStateGoldenTests` | the story tools' queued prop states (behaviour 2) sent once per tick to the viewers within range, three viewers' packets in turn: a Counting Node's setting change outside Play Mode, a state queued twice, one queued by the third, distant viewer only. |
| `L6-World-SendStateTo.hex` | the same | a prop's story state for a player it comes into view of: Counting Node and Scoreboard numbers outside and in Play Mode, a Logic Filter's two lights in Play Mode. |
