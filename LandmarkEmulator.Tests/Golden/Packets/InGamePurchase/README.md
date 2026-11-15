# InGamePurchase 0x45 goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L8) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `World-Request-<case>.hex` | `Packets/Economy/InGamePurchaseGoldenTests` | what the player is sent for each InGamePurchaseBase request fed through the receive path, in-process commerce on the empty character database: wallet 0x0B, server status 0x0D, account info 0x1A, ProductCreate 0x2F / TemplateProductCreate 0x30 (not found, site not found, price too low, no name, short), ProductRemove 0x32, ProductUpdate 0x34 (with and without the contest bytes, short), FollowCreator 0x35 / UnFollowCreator 0x36, RequestAccountStore 0x37, CommerceSearch 0x3E (a query, one over 100 characters, none), GetProductForReview 0x40, SubmitProductReview 0x43, IsTemplateValid 0x4D, ModifyScreenshots 0x4A, SpiceWebAuthUrl 0x2A, PointOfNeed 0x47 type 0, an unhandled sub, a body with no whole sub. |
| `World-Send-<case>.hex` | same | the world's send sites called directly (listing fee off, then on where it changes the bytes): CommerceConfiguration 0x2E, WalletInfoResponse 0x0C (and WalletChanged), ProductCreateResponse 0x31, the refused review answers 0x44 / 0x41, AccountStore 0x39 (followings, a design and a site, then empty), StoreBundles 0x05 (Send then an unchanged Refresh), the commerce client while the service is unreachable. |
| `Commerce-Builders.hex` | same | every InGamePurchase packet the commerce service's `ClientPackets` builds (0x0C, 0x0E, 0x1B, 0x31, 0x39, 0x41, 0x3A, 0x3B, 0x44), whole packets. |
