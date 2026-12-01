$ErrorActionPreference = 'Stop'
[Console]::InputEncoding = New-Object System.Text.UTF8Encoding($false)
[Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false)
function Enc([string]$value) { [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($value)) }
try {
    Add-Type -AssemblyName System.Runtime.WindowsRuntime
    $null = [Windows.Media.Ocr.OcrEngine, Windows.Foundation, ContentType=WindowsRuntime]
    $null = [Windows.Storage.StorageFile, Windows.Storage, ContentType=WindowsRuntime]
    $null = [Windows.Storage.Streams.IRandomAccessStream, Windows.Storage.Streams, ContentType=WindowsRuntime]
    $null = [Windows.Graphics.Imaging.BitmapDecoder, Windows.Graphics.Imaging, ContentType=WindowsRuntime]
    $null = [Windows.Graphics.Imaging.SoftwareBitmap, Windows.Graphics.Imaging, ContentType=WindowsRuntime]
    $null = [Windows.Media.Ocr.OcrResult, Windows.Foundation, ContentType=WindowsRuntime]
    $asTask = [System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object {
        $_.Name -eq 'AsTask' -and $_.IsGenericMethod -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation' + [char]96 + '1'
    } | Select-Object -First 1
    function Await($operation, [Type]$type) {
        $task = $asTask.MakeGenericMethod($type).Invoke($null, @($operation))
        $task.Wait()
        return $task.Result
    }
    $language = [Windows.Media.Ocr.OcrEngine]::AvailableRecognizerLanguages | Where-Object LanguageTag -like 'zh*' | Select-Object -First 1
    if ($null -eq $language) { $language = [Windows.Media.Ocr.OcrEngine]::AvailableRecognizerLanguages | Select-Object -First 1 }
    if ($null -eq $language) { throw 'Windows OCR language component is not installed.' }
    $engine = [Windows.Media.Ocr.OcrEngine]::TryCreateFromLanguage($language)
    if ($null -eq $engine) { throw 'Windows OCR engine could not be initialized.' }
    [Console]::WriteLine('READY:' + $language.LanguageTag)
    while ($null -ne ($request = [Console]::ReadLine())) {
        if ($request -eq 'QUIT') { break }
        $stream = $null; $bitmap = $null
        try {
            $path = [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($request))
            $file = Await ([Windows.Storage.StorageFile]::GetFileFromPathAsync($path)) ([Windows.Storage.StorageFile])
            $stream = Await ($file.OpenAsync([Windows.Storage.FileAccessMode]::Read)) ([Windows.Storage.Streams.IRandomAccessStream])
            $decoder = Await ([Windows.Graphics.Imaging.BitmapDecoder]::CreateAsync($stream)) ([Windows.Graphics.Imaging.BitmapDecoder])
            $bitmap = Await ($decoder.GetSoftwareBitmapAsync()) ([Windows.Graphics.Imaging.SoftwareBitmap])
            $recognized = Await ($engine.RecognizeAsync($bitmap)) ([Windows.Media.Ocr.OcrResult])
            $doc = New-Object System.Xml.XmlDocument
            $page = $doc.CreateElement('page'); $null = $doc.AppendChild($page)
            $page.SetAttribute('width', [string]$bitmap.PixelWidth); $page.SetAttribute('height', [string]$bitmap.PixelHeight)
            if ($null -ne $recognized.TextAngle) { $page.SetAttribute('angle', ([double]$recognized.TextAngle).ToString([Globalization.CultureInfo]::InvariantCulture)) }
            foreach ($line in $recognized.Lines) {
                $left = [double]::MaxValue; $top = [double]::MaxValue; $right = 0.0; $bottom = 0.0
                foreach ($word in $line.Words) {
                    $b = $word.BoundingRect
                    $left = [Math]::Min($left, $b.X); $top = [Math]::Min($top, $b.Y)
                    $right = [Math]::Max($right, $b.X + $b.Width); $bottom = [Math]::Max($bottom, $b.Y + $b.Height)
                }
                if ($right -le $left -or $bottom -le $top) { continue }
                $node = $doc.CreateElement('line'); $node.SetAttribute('text', $line.Text)
                $node.SetAttribute('x', $left.ToString([Globalization.CultureInfo]::InvariantCulture)); $node.SetAttribute('y', $top.ToString([Globalization.CultureInfo]::InvariantCulture))
                $node.SetAttribute('height', ($bottom - $top).ToString([Globalization.CultureInfo]::InvariantCulture))
                $node.SetAttribute('width', ($right - $left).ToString([Globalization.CultureInfo]::InvariantCulture))
                $null = $page.AppendChild($node)
            }
            [Console]::WriteLine('RESULT:' + (Enc $doc.OuterXml))
        } catch { [Console]::WriteLine('ERROR:' + (Enc $_.Exception.Message)) }
        finally { if ($null -ne $bitmap) { $bitmap.Dispose() }; if ($null -ne $stream) { $stream.Dispose() } }
    }
} catch { [Console]::WriteLine('ERROR:' + (Enc $_.Exception.Message)); exit 1 }
