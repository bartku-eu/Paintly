function Write-StartInfo {
    param(
        [Parameter(Mandatory = $true)][string]$TemplatePath,
        [Parameter(Mandatory = $true)][string]$Destination,
        [Parameter(Mandatory = $true)][string]$AppName,
        [Parameter(Mandatory = $true)][string]$Version,
        [Parameter(Mandatory = $true)][string]$ExeName,
        [Parameter(Mandatory = $true)][string]$Phase,
        [Parameter(Mandatory = $true)][string]$DeploymentMode,
        [Parameter(Mandatory = $true)][string]$RuntimeRequirement,
        [bool]$WindowsHost = $false
    )
    $launchHint = if ($WindowsHost) { "$AppName.lnk albo $ExeName" } else { $ExeName }
    $shortcutNote = if ($WindowsHost) {
        "Skrót $AppName.lnk jest przygotowany dla lokalnego położenia paczki. Po przeniesieniu paczki na inny komputer uruchom $ExeName lub utwórz skrót ponownie."
    } else {
        "Skrót $AppName.lnk nie jest dołączony w paczce zbudowanej na Linux; uruchom $ExeName bezpośrednio."
    }
    $replacements = [ordered]@{
        '{{APP_NAME}}' = $AppName
        '{{VERSION}}' = $Version
        '{{PHASE}}' = $Phase
        '{{DEPLOYMENT_MODE}}' = $DeploymentMode
        '{{EXE}}' = $ExeName
        '{{LAUNCH_HINT}}' = $launchHint
        '{{SHORTCUT_NOTE}}' = $shortcutNote
        '{{RUNTIME_REQUIREMENT}}' = $RuntimeRequirement
    }
    $text = [IO.File]::ReadAllText($TemplatePath)
    foreach ($token in $replacements.Keys) { $text = $text.Replace($token, $replacements[$token]) }
    if ($text -match '\{\{[A-Z_]+\}\}') { throw 'START.txt zawiera nierozwinięty placeholder.' }
    [IO.File]::WriteAllText($Destination, $text, [Text.UTF8Encoding]::new($true))
}
