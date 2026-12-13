# SDK Everything

`Everything64.dll` vient du SDK Everything de voidtools (`https://www.voidtools.com/Everything-SDK.zip`,
licence MIT : `LICENCE-SDK.txt`), SHA-256
`81b5be18126acd2c2b913f8f4a821e476b18393cdd3debd03387c50afd8db88f`. Elle parle au client
Everything 1.4 par IPC ; Everything 1.5 a son propre SDK (à revoir avant d'y passer).

Elle est copiée à côté de `Vitrine.exe` et incluse dans l'exe unique à la publication
(`IncludeNativeLibrariesForSelfExtract`) : rien à installer sur le PC.
