
#requires -version 5.1
Add-Type -AssemblyName System.Drawing

$OutDir = "C:\Users\joseph\source\repos\Panobticon-field_addons_GH\src\Panobticon.Components\Resources"

function Col($r,$g,$b,$a=255){ [System.Drawing.Color]::FromArgb($a,$r,$g,$b) }
function SBr($c){ New-Object System.Drawing.SolidBrush($c) }
function Pn($c,$w=1.5){ New-Object System.Drawing.Pen($c,$w) }
function Ptf($x,$y){ New-Object System.Drawing.PointF([float]$x,[float]$y) }

function Make-Icon([string]$Name,[scriptblock]$Draw){
    $bmp = New-Object System.Drawing.Bitmap(24,24)
    $g   = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode   = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::Half
    $g.Clear([System.Drawing.Color]::Transparent)
    try { & $Draw $g } catch { Write-Warning "  [warn] $Name : $_" }
    $g.Dispose()
    $p = Join-Path $OutDir "$Name.png"
    $bmp.Save($p, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    Write-Host "  $Name.png"
}

function RndFill($g,$br,$x,$y,$w,$h,$r=3){
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    $p.AddArc([float]$x,            [float]$y,            [float]($r*2),[float]($r*2),180, 90)
    $p.AddArc([float]($x+$w-$r*2), [float]$y,            [float]($r*2),[float]($r*2),270, 90)
    $p.AddArc([float]($x+$w-$r*2), [float]($y+$h-$r*2), [float]($r*2),[float]($r*2),  0, 90)
    $p.AddArc([float]$x,            [float]($y+$h-$r*2), [float]($r*2),[float]($r*2), 90, 90)
    $p.CloseFigure()
    $g.FillPath($br,$p)
    $p.Dispose()
}

function Bg($g,$c){ $br=SBr $c; $g.FillRectangle($br,0,0,24,24); $br.Dispose() }

# Reliable arrow head using GraphicsPath (avoids FillPolygon overload ambiguity)
function ArrowHead($g,$col,$tx,$ty,$dx,$dy,$sz=3.5){
    $len=[Math]::Sqrt($dx*$dx+$dy*$dy)
    if($len -lt 0.001){ return }
    $nx=-$dy/$len; $ny=$dx/$len
    $pts=[System.Drawing.PointF[]]@(
        (Ptf $tx $ty),
        (Ptf ($tx-$dx/$len*$sz+$nx*$sz*0.5) ($ty-$dy/$len*$sz+$ny*$sz*0.5)),
        (Ptf ($tx-$dx/$len*$sz-$nx*$sz*0.5) ($ty-$dy/$len*$sz-$ny*$sz*0.5))
    )
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $path.AddPolygon($pts)
    $br = SBr $col
    $g.FillPath($br,$path)
    $br.Dispose(); $path.Dispose()
}

function FillEye($g,$whC,$dkC,$cx,$cy,$rx,$ry){
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $path.AddEllipse([float]($cx-$rx),[float]($cy-$ry*0.7),[float]($rx*2),[float]($ry*1.4))
    $brW = SBr $whC; $g.FillPath($brW,$path); $brW.Dispose(); $path.Dispose()
    $iR=[float]($ry*0.75)
    $brD=SBr $dkC; $g.FillEllipse($brD,[float]($cx-$iR),[float]($cy-$iR),[float]($iR*2),[float]($iR*2)); $brD.Dispose()
    $pR=[float]($iR*0.45)
    $brB=SBr (Col 20 20 20); $g.FillEllipse($brB,[float]($cx-$pR),[float]($cy-$pR),[float]($pR*2),[float]($pR*2)); $brB.Dispose()
    $pnE=Pn $dkC 1.5
    $g.DrawArc($pnE,[float]($cx-$rx),[float]($cy-$ry),[float]($rx*2),[float]($ry*2),200,140)
    $g.DrawArc($pnE,[float]($cx-$rx),[float]($cy-$ry),[float]($rx*2),[float]($ry*2), 20,140)
    $pnE.Dispose()
}

$Blue   = Col  68 114 196
$BBlue  = Col  40  80 160
$Org    = Col 237 125  49
$BOr    = Col 180  80  20
$Indigo = Col  31  56 100
$White  = [System.Drawing.Color]::White
$Yellow = Col 255 220  50
$LBlue  = Col 140 190 255
$LRed   = Col 255 130 110

Write-Host "Fixing 4 icons..."

# ── buildingloader_icon (fixed arrow) ────────────────────────────────────────
Make-Icon "buildingloader_icon" {
    param($g)
    Bg $g $Blue
    $wh  = SBr $White
    $dk  = SBr $BBlue
    $yel = SBr $Yellow

    $g.FillRectangle($wh,  3.0, 5.0, 11.0, 15.0)   # building body
    $g.FillRectangle($dk,  6.0,14.0,  4.5,  6.0)   # door
    $g.FillRectangle($dk,  4.5, 6.5,  3.0,  3.0)   # windows
    $g.FillRectangle($dk,  9.0, 6.5,  3.0,  3.0)
    $g.FillRectangle($dk,  4.5,11.0,  3.0,  3.0)
    $g.FillRectangle($dk,  9.0,11.0,  3.0,  3.0)
    $g.FillRectangle($yel, 4.5, 6.5,  3.0,  3.0)   # lit window

    # Arrow: line from right edge, pointing left into building
    $pn = Pn $White 2.0
    $g.DrawLine($pn, 16.0, 12.0, 21.0, 12.0)
    $pn.Dispose()
    ArrowHead $g $White 15.0 12.0 -1.0 0.0 3.5

    $wh.Dispose(); $dk.Dispose(); $yel.Dispose()
}

# ── cctvloader_icon (fixed arrow) ────────────────────────────────────────────
Make-Icon "cctvloader_icon" {
    param($g)
    Bg $g $Blue
    $wh = SBr $White
    $dk = SBr $BBlue

    RndFill $g $wh 2.0 9.0 14.0 7.0 2    # camera body
    $g.FillEllipse($dk, 3.5, 10.0, 5.5, 5.5)   # lens outer
    $brL = SBr $LBlue; $g.FillEllipse($brL, 5.0, 11.5, 2.5, 2.5); $brL.Dispose()  # lens inner
    $pn = Pn $White 2.0; $g.DrawLine($pn, 16.0, 12.5, 20.0, 8.0); $pn.Dispose()   # mount arm

    # Yellow download arrow (↓) — import data
    $pnY = Pn $Yellow 1.8
    $g.DrawLine($pnY, 20.5, 14.0, 20.5, 20.0)
    $pnY.Dispose()
    ArrowHead $g $Yellow 20.5 20.5 0.0 1.0 3.0

    $wh.Dispose(); $dk.Dispose()
}

# ── exposure_icon (fixed inward arrows) ──────────────────────────────────────
Make-Icon "exposure_icon" {
    param($g)
    Bg $g $Org
    $wh = SBr $White
    $dk = SBr $BOr

    FillEye $g $White $BOr 12.0 13.0 8.0 4.5

    $pn = Pn $White 1.5
    # arrows pointing TOWARD eye
    $g.DrawLine($pn, 12.0, 2.5, 12.0, 7.0); ArrowHead $g $White 12.0 8.5  0.0  1.0 2.8  # top
    $g.DrawLine($pn,  2.0,13.0,  3.5,13.0); ArrowHead $g $White  4.5 13.0  1.0  0.0 2.8  # left
    $g.DrawLine($pn, 22.0,13.0, 20.5,13.0); ArrowHead $g $White 19.5 13.0 -1.0  0.0 2.8  # right
    $pn.Dispose()
    $wh.Dispose(); $dk.Dispose()
}

# ── subjectpressure_icon (fixed — LinearGradientBrush instead of Path) ───────
Make-Icon "subjectpressure_icon" {
    param($g)
    # Background: dark blue → dark red radial suggestion via linear gradient corner-to-corner
    $lb = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        (New-Object System.Drawing.Point(0,  0)),
        (New-Object System.Drawing.Point(24,24)),
        $Indigo,
        (Col 120 0 20))
    $g.FillRectangle($lb, 0,0,24,24); $lb.Dispose()

    # Subject: white circle (person symbol)
    $wh = SBr $White
    $g.FillEllipse($wh, 7.5, 7.5, 9.0, 9.0)
    $dk = SBr $Indigo
    $g.FillEllipse($dk, 10.0, 9.5, 4.0, 4.0)    # head
    $g.FillRectangle($dk, 9.5, 13.0, 5.0, 2.5)  # body
    $dk.Dispose(); $wh.Dispose()

    # Pressure arrows converging inward (4 directions)
    $pnR = Pn $LRed 1.5
    $g.DrawLine($pnR, 12.0,  1.5, 12.0, 6.5);  ArrowHead $g $LRed 12.0  7.5  0.0  1.0 2.8  # top
    $g.DrawLine($pnR, 12.0, 22.5, 12.0,18.5);  ArrowHead $g $LRed 12.0 16.5  0.0 -1.0 2.8  # bottom
    $g.DrawLine($pnR,  1.5, 12.0,  6.0,12.0);  ArrowHead $g $LRed  7.5 12.0  1.0  0.0 2.8  # left
    $g.DrawLine($pnR, 22.5, 12.0, 18.0,12.0);  ArrowHead $g $LRed 16.5 12.0 -1.0  0.0 2.8  # right
    $pnR.Dispose()
}

Write-Host ""
Write-Host "Done."