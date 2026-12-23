# Native Messaging host for scrap site-config Chrome extension.
# Protocol: 4-byte little-endian length + UTF-8 JSON (Chrome native messaging).
$ErrorActionPreference = 'Stop'

function Read-Message {
    $lenBytes = New-Object byte[] 4
    $read = [Console]::OpenStandardInput().Read($lenBytes, 0, 4)
    if ($read -lt 4) {
        return $null
    }
    if (-not [BitConverter]::IsLittleEndian) {
        [Array]::Reverse($lenBytes)
    }
    $len = [BitConverter]::ToInt32($lenBytes, 0)
    if ($len -le 0 -or $len -gt 10MB) {
        throw "Invalid message length: $len"
    }
    $buf = New-Object byte[] $len
    $offset = 0
    $stdin = [Console]::OpenStandardInput()
    while ($offset -lt $len) {
        $n = $stdin.Read($buf, $offset, $len - $offset)
        if ($n -le 0) {
            throw "Unexpected EOF reading message body"
        }
        $offset += $n
    }
    $json = [System.Text.Encoding]::UTF8.GetString($buf)
    return $json | ConvertFrom-Json
}

function Write-Message($obj) {
    $json = $obj | ConvertTo-Json -Compress -Depth 10
    $bytes = [System.Text.Encoding]::UTF8.GetBytes($json)
    $lenBytes = [BitConverter]::GetBytes([int]$bytes.Length)
    if (-not [BitConverter]::IsLittleEndian) {
        [Array]::Reverse($lenBytes)
    }
    $stdout = [Console]::OpenStandardOutput()
    $stdout.Write($lenBytes, 0, 4)
    $stdout.Write($bytes, 0, $bytes.Length)
    $stdout.Flush()
}

function Find-Scrap {
    $cmd = Get-Command scrap -ErrorAction SilentlyContinue
    if ($cmd) {
        return $cmd.Source
    }
    foreach ($c in @(
            (Join-Path $env:USERPROFILE '.dotnet\tools\scrap.exe'),
            (Join-Path $env:USERPROFILE '.dotnet\tools\scrap')
        )) {
        if (Test-Path $c) {
            return $c
        }
    }
    return $null
}

function Invoke-Scrap([string[]]$Arguments) {
    $scrap = Find-Scrap
    if (-not $scrap) {
        return [ordered]@{
            ok        = $false
            error     = 'scrap CLI not found on PATH or ~/.dotnet/tools'
            stdout    = ''
            stderr    = ''
            exitCode  = -1
            scrapPath = $null
            args      = $Arguments
        }
    }

    $psi = New-Object System.Diagnostics.ProcessStartInfo
    $psi.FileName = $scrap
    $psi.Arguments = ($Arguments | ForEach-Object {
            if ($_ -match '[\s"]') { '"' + ($_ -replace '"', '\"') + '"' } else { $_ }
        }) -join ' '
    $psi.RedirectStandardOutput = $true
    $psi.RedirectStandardError = $true
    $psi.UseShellExecute = $false
    $psi.CreateNoWindow = $true

    $p = [System.Diagnostics.Process]::Start($psi)
    $stdout = $p.StandardOutput.ReadToEnd()
    $stderr = $p.StandardError.ReadToEnd()
    [void]$p.WaitForExit(120000)

    return [ordered]@{
        ok        = ($p.ExitCode -eq 0)
        exitCode  = $p.ExitCode
        stdout    = $stdout
        stderr    = $stderr
        scrapPath = $scrap
        args      = $Arguments
    }
}

try {
    $msg = Read-Message
    if ($null -eq $msg) {
        exit 0
    }

    switch ($msg.op) {
        'ping' {
            Write-Message ([ordered]@{ ok = $true; pong = $true; version = '0.1.0' })
        }
        'traverse' {
            if (-not $msg.siteName) {
                Write-Message ([ordered]@{ ok = $false; error = 'siteName required' })
                break
            }
            $result = Invoke-Scrap @('traverse', [string]$msg.siteName)
            $result['op'] = 'traverse'
            Write-Message $result
        }
        'resources' {
            if (-not $msg.siteName) {
                Write-Message ([ordered]@{ ok = $false; error = 'siteName required' })
                break
            }
            $args = [System.Collections.Generic.List[string]]::new()
            $args.Add('resources')
            $args.Add([string]$msg.siteName)
            if ($msg.pageUrl) {
                $args.Add('-u')
                $args.Add([string]$msg.pageUrl)
            }
            $result = Invoke-Scrap $args.ToArray()
            $result['op'] = 'resources'
            Write-Message $result
        }
        default {
            Write-Message ([ordered]@{ ok = $false; error = "Unknown op: $($msg.op)" })
        }
    }
}
catch {
    try {
        Write-Message ([ordered]@{ ok = $false; error = $_.Exception.Message })
    }
    catch {
        # ignore write failures on broken pipe
    }
    exit 1
}
