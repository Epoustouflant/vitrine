<#
  Place d'essai de Vitrine sur le PC : un seul fil essaie l'app à la fois, les autres attendent
  leur tour dans une file.

  Usage (depuis un fil, par mcp__pc__powershell) :
    & "$env:USERPROFILE\Vitrine-essais\place-pc.ps1" prendre <fil> [-Attente <s>]
    & "$env:USERPROFILE\Vitrine-essais\place-pc.ps1" liberer <fil>
    & "$env:USERPROFILE\Vitrine-essais\place-pc.ps1" etat

  prendre : prend la place, ou attend son tour (au plus -Attente secondes, 90 par défaut) ; si la
            place est déjà au fil, la prolonge. Code 0 : place prise ; 2 : toujours en attente,
            relancer la même commande.
  liberer : arrête la copie d'essai du fil, efface ses dossiers d'essai, rend la place et sort de
            la file. À lancer à la fin, même en cas d'échec.
  etat    : qui occupe la place, depuis quand, et qui attend.

  Une place non prolongée depuis -Duree minutes (20 par défaut) est périmée : le fil suivant la
  reprend, et la copie d'essai du fil périmé est arrêtée et effacée. Un fil en file qui n'a pas
  relancé « prendre » depuis 5 minutes en sort.

  Conventions d'un essai du fil <n> : exe dans %USERPROFILE%\Vitrine-<n>\, lancé avec
  --instance fil-<n> (dossier %APPDATA%\Vitrine-fil-<n>). La copie installée n'est jamais touchée.
#>
param(
    [Parameter(Position = 0)][ValidateSet('prendre', 'liberer', 'etat')][string]$Action = 'etat',
    [Parameter(Position = 1)][string]$Fil,
    [int]$Attente = 90,
    [int]$Duree = 20,
    [int]$OubliFile = 300,
    [string]$Dossier = (Join-Path $env:USERPROFILE 'Vitrine-essais'),
    [string]$NomVerrou = 'Local\Vitrine-essais-place'
)

$ErrorActionPreference = 'Stop'
$etatFichier = Join-Path $Dossier 'place.json'
$journalFichier = Join-Path $Dossier 'journal.txt'
$utf8 = New-Object System.Text.UTF8Encoding($false)

function Maintenant { [DateTimeOffset]::UtcNow.ToUnixTimeSeconds() }

function Heure([long]$s) {
    [DateTimeOffset]::FromUnixTimeSeconds($s).ToLocalTime().ToString('HH:mm:ss')
}

function Duree([long]$s) {
    $m = [math]::Floor($s / 60)
    if ($m -ge 1) { "$m min" } else { "$s s" }
}

function Noter([string]$texte) {
    $ligne = '{0} {1}' -f (Get-Date).ToString('yyyy-MM-dd HH:mm:ss'), $texte
    [IO.File]::AppendAllText($journalFichier, $ligne + "`r`n", $utf8)
}

function Lire {
    $e = $null
    if (Test-Path $etatFichier) {
        $texte = [IO.File]::ReadAllText($etatFichier, $utf8)
        if ($texte.Trim()) { $e = $texte | ConvertFrom-Json }
    }
    $file = @()
    $occupant = $null
    if ($e) {
        $occupant = $e.occupant
        if ($null -ne $e.file) { $file = @($e.file | Where-Object { $_ }) }
    }
    [pscustomobject]@{ occupant = $occupant; file = [object[]]$file }
}

function Ecrire($e) {
    $objet = [pscustomobject]@{ occupant = $e.occupant; file = [object[]]@($e.file) }
    [IO.File]::WriteAllText($etatFichier, ($objet | ConvertTo-Json -Depth 5), $utf8)
}

# Section critique : un mutex nommé de la session, rendu même si le script plante.
function SousVerrou([scriptblock]$bloc) {
    $mutex = New-Object System.Threading.Mutex($false, $NomVerrou)
    $tenu = $false
    try {
        try { $tenu = $mutex.WaitOne(15000) } catch [System.Threading.AbandonedMutexException] { $tenu = $true }
        if (-not $tenu) { throw "Le verrou de la place ne se libère pas : relancer la commande." }
        & $bloc
    } finally {
        if ($tenu) { $mutex.ReleaseMutex() }
        $mutex.Dispose()
    }
}

# Arrête la copie d'essai du fil et efface ses dossiers. Ne touche jamais à la copie installée.
function Nettoyer([string]$f) {
    $dossierExe = Join-Path $env:USERPROFILE "Vitrine-$f"
    $motif = "--instance\s+`"?(fil-)?$f`"?(\s|$)"
    $procs = @(Get-CimInstance Win32_Process | Where-Object {
            ($_.ExecutablePath -and $_.ExecutablePath.StartsWith($dossierExe + '\', [StringComparison]::OrdinalIgnoreCase)) -or
            ($_.Name -eq 'Vitrine.exe' -and $_.CommandLine -match $motif)
        })
    foreach ($p in $procs) {
        Stop-Process -Id $p.ProcessId -Force -ErrorAction SilentlyContinue
        Wait-Process -Id $p.ProcessId -Timeout 10 -ErrorAction SilentlyContinue
    }
    $effaces = @()
    foreach ($d in @($dossierExe, (Join-Path $env:APPDATA "Vitrine-fil-$f"), (Join-Path $env:APPDATA "Vitrine-$f"))) {
        if (Test-Path $d) {
            Remove-Item $d -Recurse -Force -ErrorAction SilentlyContinue
            if (Test-Path $d) { Write-Output "Impossible d'effacer $d : un fichier est encore ouvert. Relancer « liberer »." }
            else { $effaces += $d }
        }
    }
    $texte = "copie du fil $f : $($procs.Count) processus arrêté(s)"
    if ($effaces.Count) { $texte += ', effacé : ' + ($effaces -join ', ') }
    $texte
}

# Retire de l'état la place périmée (et nettoie sa copie) et les fils oubliés de la file.
function Purger($e) {
    $t = Maintenant
    if ($e.occupant -and ($t - [long]$e.occupant.vu) -gt ($Duree * 60)) {
        $perime = [string]$e.occupant.fil
        $e.occupant = $null
        $bilan = Nettoyer $perime
        Noter "place du fil $perime périmée (pas prolongée depuis $Duree min) : $bilan"
        Write-Output "La place du fil $perime était périmée : rendue, $bilan."
    }
    $gardes = @($e.file | Where-Object { ($t - [long]$_.vu) -le $OubliFile })
    foreach ($x in @($e.file | Where-Object { ($t - [long]$_.vu) -gt $OubliFile })) {
        Noter "fil $($x.fil) sorti de la file (n'a pas relancé « prendre »)"
    }
    $e.file = [object[]]$gardes
}

function Decrire($e) {
    $t = Maintenant
    if ($e.occupant) {
        $o = $e.occupant
        $reste = ($Duree * 60) - ($t - [long]$o.vu)
        "Place : fil $($o.fil), depuis $(Heure $o.depuis) ; périmée dans $(Duree ([math]::Max(0, $reste))) sans « prendre »."
    } else {
        'Place : libre.'
    }
    if ($e.file.Count) {
        $i = 0
        'File : ' + (($e.file | ForEach-Object { $i++; "$i. fil $($_.fil) (arrivé à $(Heure $_.arrivee))" }) -join ' ; ')
    } else {
        'File : vide.'
    }
}

if (-not (Test-Path $Dossier)) { New-Item -ItemType Directory -Path $Dossier | Out-Null }
if ($Action -ne 'etat' -and $Fil -notmatch '^\d+$') {
    Write-Output "Donner le numéro du fil : place-pc.ps1 $Action <numéro>."
    exit 1
}

switch ($Action) {
    'etat' {
        SousVerrou { $e = Lire; Purger $e; Ecrire $e; Decrire $e }
        exit 0
    }

    'liberer' {
        $bilan = Nettoyer $Fil
        SousVerrou {
            $e = Lire
            $avait = $e.occupant -and [string]$e.occupant.fil -eq $Fil
            if ($avait) { $e.occupant = $null }
            $e.file = [object[]]@($e.file | Where-Object { [string]$_.fil -ne $Fil })
            Purger $e
            Ecrire $e
            if ($avait) { Noter "fil $Fil rend la place : $bilan"; Write-Output "Place rendue. $bilan." }
            else { Noter "fil $Fil nettoie sans tenir la place : $bilan"; Write-Output "Le fil $Fil ne tenait pas la place. $bilan." }
            Decrire $e
        }
        exit 0
    }

    'prendre' {
        $debut = Get-Date
        while ($true) {
            $resultat = SousVerrou {
                $e = Lire
                Purger $e
                $t = Maintenant
                $r = $null
                if ($e.occupant -and [string]$e.occupant.fil -eq $Fil) {
                    $e.occupant.vu = $t
                    $r = 'prolongee'
                } else {
                    $moi = @($e.file | Where-Object { [string]$_.fil -eq $Fil })
                    if ($moi.Count) { $moi[0].vu = $t }
                    else {
                        $e.file = [object[]](@($e.file) + [pscustomobject]@{ fil = $Fil; arrivee = $t; vu = $t })
                        Noter "fil $Fil entre dans la file"
                    }
                    if (-not $e.occupant -and [string]$e.file[0].fil -eq $Fil) {
                        $e.occupant = [pscustomobject]@{ fil = $Fil; depuis = $t; vu = $t }
                        $e.file = [object[]]@($e.file | Select-Object -Skip 1)
                        Noter "fil $Fil prend la place"
                        $r = 'prise'
                    }
                }
                Ecrire $e
                if ($r) { $r } else { 'attente'; Decrire $e }
            }
            $statut = @($resultat)
            $code = @($statut | Where-Object { $_ -in 'prise', 'prolongee', 'attente' })[0]
            $messages = @($statut | Where-Object { $_ -notin 'prise', 'prolongee', 'attente' })
            if ($code -eq 'prise') {
                $messages | Where-Object { $_ -like 'La place du fil*' }
                Write-Output "Place prise par le fil $Fil pour $Duree min, prolongée à chaque « prendre ». Libérer à la fin : place-pc.ps1 liberer $Fil."
                exit 0
            }
            if ($code -eq 'prolongee') {
                Write-Output "Place du fil $Fil prolongée de $Duree min."
                exit 0
            }
            if (((Get-Date) - $debut).TotalSeconds -ge $Attente) {
                Write-Output "Pas encore ton tour : relancer « prendre $Fil » (sinon sortie de la file dans $(Duree $OubliFile))."
                $messages
                exit 2
            }
            Start-Sleep -Seconds 3
        }
    }
}
