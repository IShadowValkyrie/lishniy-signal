# Optional TOP SECRET notebook

TOP SECRET contains four encrypted records, K1–K4. A separate folded K5 note is available in a drawer compartment after a valid K4 proof reveals its location. Opening or finding a record does not award its achievement. Each page has a separate achievement for submitting its decrypted confirmation code.

The reader supports mouse-only play: copy ciphertext, solve externally, copy the 32-letter confirmation code, then choose Paste and verify. It accepts Russian letters with spaces and case differences. It never reads the clipboard without that button press. Reading pauses the shift and restores its previous pause state on closing. These records are optional and do not identify the current impostor or alter the main ending.

## Public asset boundary

`Assets/_Game/Resources/Settings/SecretNotebook.json` contains four ciphertexts, SHA-256 verifiers for independent random confirmation codes, and an authenticated encrypted envelope for the fifth record. The envelope contains only K5 ciphertext, its verifier and a drawer identifier. It is opened with a key derived from the submitted K4 confirmation code. No plaintext narrative, cipher keys, confirmation codes or one-time pad belong in the repository, build or public documentation. Do not add a local author pack as test fixtures.

Discovery progress uses local PlayerPrefs. After K4, the game caches only the recovered K5 ciphertext, verifier and drawer identifier. It does not save the submitted confirmation code. This is local achievement tracking rather than a competitive anti-cheat system.

## Author verification

The authoring pack, solutions, all keys and K5 one-time pad are held separately in the author’s local НТО directory, outside Git. The author’s verifier checks all five cipher round trips and the authenticated K5 envelope. It must not print private values to Unity logs or command output.

For an integration run, supply an external JSON file with a `proofs` array of `{id, code}` objects using `-signal-cipher-proof-file <external-path>` together with `Signal.Editor.SmokeTest.Run`. Do not commit that file. This switches discovery progress to temporary isolated profiles. The checks cover invalid and duplicate submissions, five distinct unlocks, K4 envelope decryption, physical drawer-note gating, persistence, cleanup and modal pause restoration. Reader and achievement screenshots contain only ciphertext and public UI.

Later publication of a new puzzle set must preserve the private/public split. Regenerating K5 requires a fresh independent one-time pad, never reuse an old pad.
