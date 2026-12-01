param([string]$AssemblyPath)

$ErrorActionPreference = 'Stop'
if (-not $AssemblyPath) { $AssemblyPath = Join-Path $PSScriptRoot '..\bin\x86\Release\IND_CRM_API.exe' }
$AssemblyPath = [IO.Path]::GetFullPath($AssemblyPath)
if ([IntPtr]::Size -ne 4) {
    & "$env:WINDIR\SysWOW64\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -ExecutionPolicy Bypass -File $PSCommandPath -AssemblyPath $AssemblyPath
    exit $LASTEXITCODE
}

# Verify classification and privacy without starting the API or contacting OpenAI.
Push-Location (Split-Path -Parent $AssemblyPath)
try {
    $assembly = [Reflection.Assembly]::LoadFrom($AssemblyPath)
    $service = $assembly.GetType('IND_CRM_API.Services.IND_OpenAiAudioTranscriptionService', $true)
    $flags = [Reflection.BindingFlags]'Static,NonPublic'
    $describe = $service.GetMethod('DescribeResponse', $flags)
    $cases = @(
        @('', 'empty-body'),
        @('not-json SECRET', 'invalid-json'),
        @('[]', 'non-object-json'),
        @('{"other":"SECRET"}', 'missing'),
        @('{"text":null}', 'null'),
        @('{"text":42}', 'non-string'),
        @('{"text":{"private":"SECRET"}}', 'non-string'),
        @('{"text":"  "}', 'empty'),
        @('{"text":"SECRET transcript","languages":[{"code":"it"}]}', 'present')
    )
    foreach ($case in $cases) {
        $actual = $describe.Invoke($null, [object[]]@($case[0]))
        if ($actual -ne "textState=$($case[1])") { throw "Unexpected classification: $actual" }
        if ($actual -match 'SECRET') { throw 'Response content leaked.' }
    }
    $sanitize = $service.GetMethod('SafeDiagnosticValue', $flags)
    $safe = $sanitize.Invoke($null, [object[]]@("req_123`r`nInjected=secret" + ('x' * 200)))
    if ($safe.Length -gt 128 -or $safe -match '[\r\n=]') { throw 'Unsafe diagnostic identifier.' }
    Write-Host 'PASS: 9 response classifications and bounded single-line diagnostics; no content leakage.'
} finally { Pop-Location }
