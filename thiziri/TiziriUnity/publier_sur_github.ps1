# =============================================================================
#  publier_sur_github.ps1 - envoie le projet TiziriUnity sur GitHub
#
#  1. Créer d'abord un dépôt VIDE sur https://github.com/new (sans README,
#     sans .gitignore, sans licence), par exemple « tiziri-echos-du-tamazgha ».
#  2. Clic droit sur ce fichier > « Exécuter avec PowerShell »
#     (ou, dans un terminal ouvert dans TiziriUnity :  .\publier_sur_github.ps1 )
#  3. Coller l'adresse du dépôt quand elle est demandée.
#  La connexion à GitHub se fait dans la fenêtre qu'ouvre Git (Git Credential Manager).
# =============================================================================
$ErrorActionPreference = "Continue"
Set-Location -LiteralPath $PSScriptRoot

if (-not (Get-Command git -ErrorAction SilentlyContinue)) {
    Write-Host "Git n'est pas installé : https://git-scm.com/download/win" -ForegroundColor Red
    Read-Host "Entrée pour fermer"; exit 1
}

# Unity laisse des verrous dans Temp et Library : ces dossiers sont ignorés (.gitignore)
if (-not (Test-Path ".git")) {
    git init -b main | Out-Null
    Write-Host "Dépôt Git créé." -ForegroundColor Green
}

if (-not (git config user.name))  { git config user.name  (Read-Host "Ton nom (pour les commits)") }
if (-not (git config user.email)) { git config user.email (Read-Host "Ton e-mail GitHub") }

git add -A
$pending = git status --porcelain
if ($pending) {
    $msg = @"
Tiziri : bestiaire complet (8 créatures, 7 boss), IA, prefabs et scène Bestiaire

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
"@
    git commit -q -m $msg
    Write-Host "Commit créé." -ForegroundColor Green
} else {
    Write-Host "Rien de nouveau à enregistrer." -ForegroundColor Yellow
}

$remote = git remote get-url origin 2>$null
if (-not $remote) {
    $remote = Read-Host "Adresse du dépôt GitHub (ex. https://github.com/<pseudo>/tiziri-echos-du-tamazgha.git)"
    git remote add origin $remote
}

git push -u origin main
if ($LASTEXITCODE -eq 0) { Write-Host "Projet envoyé sur $remote" -ForegroundColor Green }
else { Write-Host "L'envoi a échoué : vérifier l'adresse du dépôt et la connexion GitHub." -ForegroundColor Red }
Read-Host "Entrée pour fermer"
