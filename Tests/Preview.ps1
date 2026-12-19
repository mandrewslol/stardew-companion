# Windows PowerShell 7. Render the production panel's recorded calls with a local test font.
param(
    [string]$Assembly = (Join-Path $PSScriptRoot 'bin/Release/net10.0/Checks.dll'),
    [System.IO.Stream]$OutputStream,
    [switch]$Verify
)
$ErrorActionPreference = 'Stop'
[void][Reflection.Assembly]::LoadFrom((Join-Path $PSHOME 'System.Drawing.Common.dll'))
$dll = [Reflection.Assembly]::LoadFrom((Resolve-Path -LiteralPath $Assembly).Path)
$frames = $dll.GetType('StardewCompanion.PanelPreview', $true).GetMethod('CaptureRoutes').Invoke($null, @())
$image = [Drawing.Bitmap]::new(828, 866)
$g = [Drawing.Graphics]::FromImage($image)
$g.TextRenderingHint = [Drawing.Text.TextRenderingHint]::AntiAliasGridFit
$format = [Drawing.StringFormat]::GenericTypographic

function Write-PreviewLabel([string]$Text, [int]$X, [int]$Y, [float]$Size, [Drawing.Color]$Color, [string]$Face = 'Segoe UI Semibold') {
    $font = [Drawing.Font]::new($Face, $Size, [Drawing.FontStyle]::Regular, [Drawing.GraphicsUnit]::Pixel)
    $brush = [Drawing.SolidBrush]::new($Color)
    try { $g.DrawString($Text, $font, $brush, [Drawing.PointF]::new($X, $Y), $format) }
    finally { $brush.Dispose(); $font.Dispose() }
}

function Show-PreviewFrame($Frame, [int]$X, [int]$Y) {
    $xOffset = $X - ($Frame.Rectangles.X | Measure-Object -Minimum).Minimum
    $yOffset = $Y - ($Frame.Rectangles.Y | Measure-Object -Minimum).Minimum
    foreach ($call in $Frame.Calls) {
        $c = $call.Color
        $color = [Drawing.Color]::FromArgb([int](255 * $c.Alpha), $c.R, $c.G, $c.B)
        $r = $call.Bounds
        $px = [int]($r.X + $xOffset)
        $py = [int]($r.Y + $yOffset)
        if ($null -ne $call.Text) {
            Write-PreviewLabel $call.Text $px $py (19 * $call.Scale) $color
        } else {
            $fill = [Drawing.SolidBrush]::new($color)
            try { $g.FillRectangle($fill, $px, $py, $r.Width, $r.Height) }
            finally { $fill.Dispose() }
        }
    }
}

function Save-Preview([string]$Name) {
    $reference = Join-Path $PSScriptRoot "../docs/$Name"
    if ($Verify) {
        $test = Join-Path $PSScriptRoot "../obj/preview-$([guid]::NewGuid().ToString('N'))"
        [void][IO.Directory]::CreateDirectory($test)
        $candidate = Join-Path $test $Name
        $image.Save($candidate, [Drawing.Imaging.ImageFormat]::Png)
        if ((Get-FileHash -LiteralPath $candidate).Hash -ne (Get-FileHash -LiteralPath $reference).Hash) {
            throw "Preview differs from $reference. Review $candidate."
        }
        Write-Output "Verified $Name against the on-disk rendering."
    } elseif ($OutputStream) {
        $image.Save($OutputStream, [Drawing.Imaging.ImageFormat]::Png)
    } else {
        $image.Save($reference, [Drawing.Imaging.ImageFormat]::Png)
    }
}

try {
    $g.Clear([Drawing.Color]::FromArgb(237,235,220))
    $pine = [Drawing.Color]::FromArgb(42,71,55)
    $olive = [Drawing.Color]::FromArgb(89,98,74)
    Write-PreviewLabel 'STARDEW COMPANION' 48 21 14 $olive
    Write-PreviewLabel 'One trip at a time' 46 40 32 $pine 'Georgia'
    Write-PreviewLabel 'See your next stops automatically' 48 95 17 $pine
    Write-PreviewLabel 'Open a stop for directions' 436 95 17 $pine
    Write-PreviewLabel 'Look for shared errands in green' 48 466 17 $pine
    Write-PreviewLabel 'See what to gather on the same trip' 436 466 17 $pine
    Show-PreviewFrame $frames[0] 48 123
    Show-PreviewFrame $frames[1] 436 123
    Show-PreviewFrame $frames[2] 48 495
    Show-PreviewFrame $frames[3] 436 495
    Write-PreviewLabel 'Sample tasks shown with a test font.' 48 838 14 $olive 'Segoe UI'
    Save-Preview 'Route-preview.png'
} finally {
    $format.Dispose()
    $g.Dispose()
    $image.Dispose()
}
