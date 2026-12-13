<#
.SYNOPSIS
    Starts the web-api and the three servers of the OpenTelemetry sample (and, optionally, the Vue application).

.DESCRIPTION
    `dotnet run` blocks until the application stops, so each project has to run in a process of its own.
    The solution is built once, after which each project is started with `dotnet run --no-build` so that
    the projects do not build the shared projects at the same time.

.PARAMETER Mode
    Windows  - each project in its own console window (default; Windows only).
    Tabs     - each project in its own tab of a new Windows Terminal window (requires `wt`).
    Console  - all projects in the current console, with interleaved output; Ctrl+C stops them all.

.PARAMETER IncludeVue
    Also starts the Vue application (`npm run dev` in Orders.Vue); `npm install` is run first if needed.

.PARAMETER NoBuild
    Skips the `dotnet build` of the solution.

.EXAMPLE
    ./run.ps1
    ./run.ps1 -Mode Tabs -IncludeVue
    ./run.ps1 -Mode Console
#>
[CmdletBinding()]
param(
    [ValidateSet('Windows', 'Tabs', 'Console')]
    [string] $Mode = 'Windows',
    [switch] $IncludeVue,
    [switch] $NoBuild
)

$ErrorActionPreference = 'Stop'

$root = $PSScriptRoot
$projects = @(
    'Orders.WebApi',
    'Orders.Validation.Server',
    'Orders.Payment.Server',
    'Orders.Shipping.Server'
)
$runningOnWindows = [System.Environment]::OSVersion.Platform -eq [System.PlatformID]::Win32NT

if (-not $runningOnWindows -and $Mode -ne 'Console') {
    Write-Warning "Mode '$Mode' is only supported on Windows; using 'Console' instead."
    $Mode = 'Console'
}

if ($Mode -eq 'Tabs' -and -not (Get-Command wt -ErrorAction SilentlyContinue)) {
    throw "Windows Terminal ('wt') could not be found; use '-Mode Windows' or '-Mode Console' instead."
}

if (-not $NoBuild) {
    & dotnet build (Join-Path $root 'OpenTelemetry.slnx')

    if ($LASTEXITCODE -ne 0) {
        throw "The build failed (exit code $LASTEXITCODE)."
    }
}

$vueFolder = Join-Path $root 'Orders.Vue'

if ($IncludeVue -and -not (Test-Path (Join-Path $vueFolder 'node_modules'))) {
    Push-Location $vueFolder

    try {
        & npm install

        if ($LASTEXITCODE -ne 0) {
            throw "'npm install' failed (exit code $LASTEXITCODE)."
        }
    }
    finally {
        Pop-Location
    }
}

# Each entry: title, working folder and the command line to run there.
$applications = @(
    foreach ($project in $projects) {
        [pscustomobject]@{
            Title     = $project
            Folder    = $root
            Command   = 'dotnet'
            Arguments = "run --no-build --project $project/$project.csproj"
        }
    }
)

if ($IncludeVue) {
    $applications += [pscustomobject]@{
        Title     = 'Orders.Vue'
        Folder    = $vueFolder
        Command   = 'npm'
        Arguments = 'run dev'
    }
}

$shell = if (Get-Command pwsh -ErrorAction SilentlyContinue) { 'pwsh' } else { 'powershell' }

switch ($Mode) {
    'Windows' {
        foreach ($application in $applications) {
            $command = "`$Host.UI.RawUI.WindowTitle = '$($application.Title)'; $($application.Command) $($application.Arguments)"

            Start-Process $shell -WorkingDirectory $application.Folder -ArgumentList '-NoExit', '-Command', $command
        }

        Write-Host "Started $($applications.Count) applications, each in its own window."
    }

    'Tabs' {
        $tabs = foreach ($application in $applications) {
            "new-tab --title `"$($application.Title)`" --suppressApplicationTitle -d `"$($application.Folder)`" $shell -NoExit -Command $($application.Command) $($application.Arguments)"
        }

        Start-Process wt -ArgumentList ("-w new " + ($tabs -join ' ; '))

        Write-Host "Started $($applications.Count) applications in a new Windows Terminal window."
    }

    'Console' {
        $processes = foreach ($application in $applications) {
            if ($runningOnWindows -and $application.Command -eq 'npm') {
                # npm is a batch file on Windows, which can't be started directly without a new window.
                Start-Process cmd -ArgumentList '/c', "npm $($application.Arguments)" -WorkingDirectory $application.Folder -NoNewWindow -PassThru
            }
            else {
                Start-Process $application.Command -ArgumentList $application.Arguments -WorkingDirectory $application.Folder -NoNewWindow -PassThru
            }
        }

        Write-Host "Started $($applications.Count) applications; press Ctrl+C to stop them all."

        try {
            $processes | Wait-Process
        }
        finally {
            # Ctrl+C reaches every process attached to this console, so they shut down on their own;
            # whatever is still running after a few seconds is stopped along with its child processes.
            $processes | Wait-Process -Timeout 10 -ErrorAction SilentlyContinue

            foreach ($process in $processes) {
                if (-not $process.HasExited) {
                    try {
                        $process.Kill($true)
                    }
                    catch {
                        Stop-Process -Id $process.Id -Force -ErrorAction SilentlyContinue
                    }
                }
            }
        }
    }
}
