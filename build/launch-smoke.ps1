param([Parameter(Mandatory=$true)][string]$Launcher,[Parameter(Mandatory=$true)][string]$Fixture,[Parameter(Mandatory=$true)][string]$ExpectedRuntime,[Parameter(Mandatory=$true)][string]$Output)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName UIAutomationClient
Add-Type -AssemblyName UIAutomationTypes
Add-Type -AssemblyName System.Drawing
$Launcher=[IO.Path]::GetFullPath($Launcher)
$Fixture=[IO.Path]::GetFullPath($Fixture)
$ExpectedRuntime=[IO.Path]::GetFullPath($ExpectedRuntime)
$Output=[IO.Path]::GetFullPath($Output)
New-Item -ItemType Directory -Force -Path $Output|Out-Null
$starter=Start-Process -FilePath $Launcher -ArgumentList ('"'+$Fixture+'"') -PassThru
if(-not $starter.WaitForExit(20000)){throw 'Launcher timeout'}
if($starter.ExitCode -ne 0){throw ('Launcher exit: '+$starter.ExitCode)}
$child=$null
$timer=[Diagnostics.Stopwatch]::StartNew()
while($timer.Elapsed.TotalSeconds -lt 20) {
    $child=Get-Process -Name 'pdf工具包' -ErrorAction SilentlyContinue|Where-Object {$_.MainModule.FileName -eq $ExpectedRuntime -and $_.MainWindowHandle -ne 0}|Select-Object -First 1
    if($child){break}
    Start-Sleep -Milliseconds 150
}
if(-not $child){throw 'Expected packaged application window was not observed'}
$null=$child.Handle
try {
    $null=$child.WaitForInputIdle(10000)
    $root=[Windows.Automation.AutomationElement]::FromHandle($child.MainWindowHandle)
    $condition=New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::NameProperty,[IO.Path]::GetFileNameWithoutExtension($Fixture))
    $tabs=@()
    $timer.Restart()
    while($timer.Elapsed.TotalSeconds -lt 15) {
        $tabs=@($root.FindAll([Windows.Automation.TreeScope]::Descendants,$condition)|ForEach-Object {$_.Current.Name})
        if($tabs -contains [IO.Path]::GetFileNameWithoutExtension($Fixture)){break}
        Start-Sleep -Milliseconds 150
    }
    $child.Refresh()
    $facts=[ordered]@{launcher=$Launcher;launcher_exit=$starter.ExitCode;runtime=$child.MainModule.FileName;title=$child.MainWindowTitle;version=$child.MainModule.FileVersionInfo.FileVersion;tabs=$tabs}
    $facts|ConvertTo-Json -Depth 4|Set-Content -Encoding UTF8 -LiteralPath (Join-Path $Output 'observed.json')
    @($root.FindAll([Windows.Automation.TreeScope]::Descendants,[Windows.Automation.Condition]::TrueCondition)|ForEach-Object {[ordered]@{name=$_.Current.Name;type=$_.Current.ControlType.ProgrammaticName;class=$_.Current.ClassName}})|ConvertTo-Json -Depth 4|Set-Content -Encoding UTF8 -LiteralPath (Join-Path $Output 'automation-tree.json')
    if(-not $child.MainWindowTitle.StartsWith('pdf工具包 [1.3.2.0]')){throw ('Unexpected window title: '+$child.MainWindowTitle)}
    if($tabs -notcontains [IO.Path]::GetFileNameWithoutExtension($Fixture)){throw ('Forwarded PDF view missing: '+($tabs -join ', '))}
    $secondFixture=Join-Path $Output 'duplicate-forward.pdf'
    Copy-Item -LiteralPath $Fixture -Destination $secondFixture
    $again=Start-Process -FilePath $Launcher -ArgumentList ('"'+$secondFixture+'"') -PassThru
    if(-not $again.WaitForExit(20000) -or $again.ExitCode -ne 0){throw 'Second launch failed'}
    $forwardCondition=New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::NameProperty,'duplicate-forward')
    $forwarded=$false; $timer.Restart()
    while($timer.Elapsed.TotalSeconds -lt 15) {
        if($root.FindFirst([Windows.Automation.TreeScope]::Descendants,$forwardCondition)){$forwarded=$true;break}
        Start-Sleep -Milliseconds 150
    }
    if(-not $forwarded){throw 'Same-version PDF forwarding was not observed'}
    $instances=@(Get-Process -Name 'pdf工具包' -ErrorAction SilentlyContinue|Where-Object {$_.MainModule.FileName -eq $ExpectedRuntime})
    if($instances.Count -ne 1){throw 'Same-version launch created another application instance'}
    $facts.same_version_forwarded=$forwarded; $facts.same_version_instances=$instances.Count
    foreach($file in @($Launcher,$ExpectedRuntime)) {
        $icon=[Drawing.Icon]::ExtractAssociatedIcon($file)
        $bitmap=$icon.ToBitmap()
        $bitmap.Save((Join-Path $Output (([IO.Path]::GetFileNameWithoutExtension($file))+'.png')),[Drawing.Imaging.ImageFormat]::Png)
        $bitmap.Dispose();$icon.Dispose()
    }
    if(-not $child.CloseMainWindow()){throw 'CloseMainWindow failed'}
    if(-not $child.WaitForExit(15000)){throw 'Application close timeout'}
    $facts.application_exit=$child.ExitCode
    if($child.ExitCode -ne 0){throw ('Application exit: '+$child.ExitCode)}
    $facts.result='PASS'
    $facts|ConvertTo-Json -Depth 4
} finally {
    if($child -and -not $child.HasExited){$null=$child.CloseMainWindow()}
}
