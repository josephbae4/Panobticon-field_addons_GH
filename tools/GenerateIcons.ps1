
#requires -version 5.1
Add-Type -AssemblyName System.Drawing

$OutDir = "C:\Users\joseph\source\repos\Panobticon-field_addons_GH\src\Panobticon.Components\Resources"

# ── helpers ──────────────────────────────────────────────────────────────────

function Col($r,$g,$b,$a=255) { [System.Drawing.Color]::FromArgb($a,$r,$g,$b) }
function SBr($c) { New-Object System.Drawing.SolidBrush($c) }
function Pn($c,$w=1.5) { New-Object System.Drawing.Pen($c,$w) }
function Ptf($x,$y) { New-Object System.Drawing.PointF([float]$x,[float]$y) }
function Rct($x,$y,$w,$h) { New-Object System.Drawing.RectangleF([float]$x,[float]$y,[float]$w,[float]$h) }

function Make-Icon([string]$Name,[scriptblock]$Draw) {
    $bmp = New-Object System.Drawing.Bitmap(24,24)
    $g   = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode    = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.PixelOffsetMode  = [System.Drawing.Drawing2D.PixelOffsetMode]::Half
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.Clear([System.Drawing.Color]::Transparent)
    try { & $Draw $g }
    finally { $g.Dispose() }
    $path = Join-Path $OutDir "$Name.png"
    $bmp.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    Write-Host "  $Name.png"
}

# Rounded rectangle filled path
function RndFill($g,$br,$x,$y,$w,$h,$r=3) {
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    $p.AddArc([float]$x,            [float]$y,            [float]($r*2),[float]($r*2), 180, 90)
    $p.AddArc([float]($x+$w-$r*2), [float]$y,            [float]($r*2),[float]($r*2), 270, 90)
    $p.AddArc([float]($x+$w-$r*2), [float]($y+$h-$r*2), [float]($r*2),[float]($r*2),   0, 90)
    $p.AddArc([float]$x,            [float]($y+$h-$r*2), [float]($r*2),[float]($r*2),  90, 90)
    $p.CloseFigure()
    $g.FillPath($br,$p)
    $p.Dispose()
}

# Solid background (no rounding — fills all 24x24)
function Bg($g,$c) { $br=SBr $c; $g.FillRectangle($br,0,0,24,24); $br.Dispose() }

# Eye shape (horizontal lens) cx,cy = center
function DrawEye($g,$penCol,$cx,$cy,$rx,$ry) {
    $pn = Pn $penCol 1.8
    # top arc
    $g.DrawArc($pn, [float]($cx-$rx),[float]($cy-$ry),[float]($rx*2),[float]($ry*2), 200, 140)
    # bottom arc
    $g.DrawArc($pn, [float]($cx-$rx),[float]($cy-$ry),[float]($rx*2),[float]($ry*2), 20,  140)
    $pn.Dispose()
}

# Filled eye (lens + iris)
function FillEye($g,$wh,$dk,$cx,$cy,$rx,$ry) {
    # white lens fill via path
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $path.AddEllipse([float]($cx-$rx),[float]($cy-$ry*0.7),[float]($rx*2),[float]($ry*1.4))
    $g.FillPath($wh,$path)
    $path.Dispose()
    # iris
    $iR=($ry*0.7)
    $g.FillEllipse($dk,[float]($cx-$iR),[float]($cy-$iR),[float]($iR*2),[float]($iR*2))
    # pupil
    $pk=SBr (Col 20 20 20)
    $pR=($iR*0.5)
    $g.FillEllipse($pk,[float]($cx-$pR),[float]($cy-$pR),[float]($pR*2),[float]($pR*2))
    $pk.Dispose()
    # eyelid curves
    $pnW=Pn $dk 1.5
    $g.DrawArc($pnW,[float]($cx-$rx),[float]($cy-$ry),[float]($rx*2),[float]($ry*2),200,140)
    $g.DrawArc($pnW,[float]($cx-$rx),[float]($cy-$ry),[float]($rx*2),[float]($ry*2), 20,140)
    $pnW.Dispose()
}

# Small arrowhead pointing in direction dx,dy at point tx,ty
function ArrowHead($g,$br,$tx,$ty,$dx,$dy,$sz=3.5) {
    # Perpendicular
    $len=[Math]::Sqrt($dx*$dx+$dy*$dy); if($len -lt 0.001){return}
    $nx=-$dy/$len; $ny=$dx/$len
    $pts=[System.Drawing.PointF[]]@(
        (Ptf ($tx) ($ty)),
        (Ptf ($tx-$dx/$len*$sz + $nx*$sz*0.5) ($ty-$dy/$len*$sz + $ny*$sz*0.5)),
        (Ptf ($tx-$dx/$len*$sz - $nx*$sz*0.5) ($ty-$dy/$len*$sz - $ny*$sz*0.5))
    )
    $g.FillPolygon($br,$pts)
}

# Arrow line + head from (x1,y1) toward (x2,y2)
function DrawArrow($g,$pn,$br,$x1,$y1,$x2,$y2,$hSz=3.5) {
    $g.DrawLine($pn,[float]$x1,[float]$y1,[float]$x2,[float]$y2)
    $dx=$x2-$x1; $dy=$y2-$y1
    ArrowHead $g $br $x2 $y2 $dx $dy $hSz
}

# Gear / cog at cx,cy outerR innerR teeth
function DrawGear($g,$br,$cx,$cy,$outerR,$innerR,$teeth=6) {
    $da = [Math]::PI*2/$teeth
    $ht = $da*0.35
    $pts = New-Object System.Collections.Generic.List[System.Drawing.PointF]
    for($i=0;$i -lt $teeth;$i++){
        $a=$i*$da - [Math]::PI/2
        $pts.Add((Ptf ($cx+$innerR*[Math]::Cos($a-$ht))  ($cy+$innerR*[Math]::Sin($a-$ht))))
        $pts.Add((Ptf ($cx+$outerR*[Math]::Cos($a))      ($cy+$outerR*[Math]::Sin($a))))
        $pts.Add((Ptf ($cx+$outerR*[Math]::Cos($a+$ht))  ($cy+$outerR*[Math]::Sin($a+$ht))))
        $pts.Add((Ptf ($cx+$innerR*[Math]::Cos($a+$da-$ht)) ($cy+$innerR*[Math]::Sin($a+$da-$ht))))
    }
    $g.FillPolygon($br,$pts.ToArray())
}

# Clock face: circle + hour/minute hands
function DrawClock($g,$pnCol,$cx,$cy,$r) {
    $pn=Pn $pnCol 1.3
    $g.DrawEllipse($pn,[float]($cx-$r),[float]($cy-$r),[float]($r*2),[float]($r*2))
    # hour hand (9 o'clock-ish) pointing left
    $g.DrawLine($pn,[float]$cx,[float]$cy,[float]($cx-$r*0.5),[float]($cy-$r*0.1))
    # minute hand pointing up
    $g.DrawLine($pn,[float]$cx,[float]$cy,[float]$cx,[float]($cy-$r*0.7))
    $pn.Dispose()
}

# ── Color palette ─────────────────────────────────────────────────────────────

$Blue   = Col  68 114 196   # 0_Agents
$BBlue  = Col  40  80 160   # darker blue
$Org    = Col 237 125  49   # 1_Field
$BOr    = Col 180  80  20   # darker orange
$Green  = Col 112 173  71   # 2_Formation
$BGr    = Col  60 120  30   # darker green
$Purple = Col 112  48 160   # 3_Display
$BPur   = Col  70  20 110   # darker purple
$Red    = Col 192   0   0   # 5_Audit
$BRed   = Col 130   0   0   # darker red
$Indigo = Col  31  56 100   # 6_Field3D
$BInd   = Col  15  30  60
$White  = [System.Drawing.Color]::White
$LGray  = Col 210 220 235
$Yellow = Col 255 220  50
$LBlue  = Col 140 190 255
$LRed   = Col 255 130 110

Write-Host "Generating 19 icons..."
Write-Host ""

# ═════════════════════════════════════════════════════════════════════════════
# 0_AGENTS (blue)
# ═════════════════════════════════════════════════════════════════════════════

# ── buildingloader_icon ───────────────────────────────────────────────────────
Make-Icon "buildingloader_icon" {
    param($g)
    Bg $g $Blue
    $wh  = SBr $White
    $dk  = SBr $BBlue
    $yel = SBr $Yellow

    # Building body
    $g.FillRectangle($wh, 3.0, 5.0, 11.0, 15.0)
    # Door (dark cutout)
    $g.FillRectangle($dk, 6.0, 14.0, 4.5, 6.0)
    # Windows 2×2
    $g.FillRectangle($dk, 4.5, 6.5, 3.0, 3.0)
    $g.FillRectangle($dk, 9.0, 6.5, 3.0, 3.0)
    $g.FillRectangle($dk, 4.5, 11.0, 3.0, 3.0)
    $g.FillRectangle($dk, 9.0, 11.0, 3.0, 3.0)
    # Yellow lit window
    $g.FillRectangle($yel, 4.5, 6.5, 3.0, 3.0)
    # Import arrow → into building from right
    $pn = Pn $White 1.8
    $g.DrawLine($pn, 15.0, 12.0, 20.5, 12.0)
    $pn.Dispose()
    ArrowHead $g $wh 15.0 12.0 -1.0 0.0 3.5

    $wh.Dispose(); $dk.Dispose(); $yel.Dispose()
}

# ── cctvloader_icon ───────────────────────────────────────────────────────────
Make-Icon "cctvloader_icon" {
    param($g)
    Bg $g $Blue
    $wh = SBr $White
    $dk = SBr $BBlue

    # Camera body (main rectangle)
    RndFill $g $wh 2.0 9.0 14.0 7.0 2
    # Lens circle (dark)
    $g.FillEllipse($dk, 3.5, 10.0, 5.5, 5.5)
    # Lens inner (lighter)
    $lg = SBr $LBlue
    $g.FillEllipse($lg, 5.0, 11.5, 2.5, 2.5)
    $lg.Dispose()
    # Mount arm
    $pn = Pn $White 2.0
    $g.DrawLine($pn, 16.0, 12.5, 20.0, 8.0)
    $pn.Dispose()
    # Arrow pointing in
    $pn2 = Pn $Yellow 1.5
    $g.DrawLine($pn2, 20.0, 16.0, 20.0, 20.0)
    $pn2.Dispose()
    $yel = SBr $Yellow
    ArrowHead $g $yel 20.0 16.0 0.0 -1.0 3.0
    $yel.Dispose()

    $wh.Dispose(); $dk.Dispose()
}

# ── settings_icon ─────────────────────────────────────────────────────────────
Make-Icon "settings_icon" {
    param($g)
    Bg $g $Blue
    $wh = SBr $White
    $dk = SBr $BBlue

    # Outer gear ring
    DrawGear $g $wh 12.0 12.0 9.5 7.5 8
    # Inner cutout (dark) to make ring
    $g.FillEllipse($dk, 5.0, 5.0, 14.0, 14.0)
    # Hub ring (white)
    $g.FillEllipse($wh, 8.0, 8.0, 8.0, 8.0)
    # Hub hole (dark)
    $g.FillEllipse($dk, 10.0, 10.0, 4.0, 4.0)

    $wh.Dispose(); $dk.Dispose()
}

# ═════════════════════════════════════════════════════════════════════════════
# 1_FIELD (orange)
# ═════════════════════════════════════════════════════════════════════════════

# ── exposure_icon (being seen — arrows pointing at eye) ───────────────────────
Make-Icon "exposure_icon" {
    param($g)
    Bg $g $Org
    $wh = SBr $White
    $dk = SBr $BOr

    # Eye centered
    FillEye $g $wh $dk 12.0 13.0 8.0 4.5

    # 4 arrows pointing INWARD toward eye
    $pn = Pn $White 1.5
    # from top
    $g.DrawLine($pn, 12.0, 3.0, 12.0, 7.5)
    ArrowHead $g $wh 12.0 8.0  0.0  1.0 3.0
    # from left
    $g.DrawLine($pn, 2.0, 13.0, 3.0, 13.0)
    ArrowHead $g $wh 4.0 13.0  1.0  0.0 3.0
    # from right
    $g.DrawLine($pn, 22.0, 13.0, 21.0, 13.0)
    ArrowHead $g $wh 20.0 13.0 -1.0  0.0 3.0
    $pn.Dispose()

    $wh.Dispose(); $dk.Dispose()
}

# ── dynexp_icon (dynamic exposure — eye + clock) ──────────────────────────────
Make-Icon "dynexp_icon" {
    param($g)
    Bg $g $Org
    $wh = SBr $White
    $dk = SBr $BOr

    # Smaller eye (left-center)
    FillEye $g $wh $dk 9.0 13.0 6.0 3.5

    # Clock (top-right)
    $g.FillEllipse($wh, 14.0, 3.0, 8.5, 8.5)
    $g.FillEllipse($dk, 15.0, 4.0, 6.5, 6.5)
    $pn = Pn $White 1.3
    $g.DrawLine($pn, 18.25, 7.25, 18.25, 4.8)    # minute hand up
    $g.DrawLine($pn, 18.25, 7.25, 20.5,  7.25)   # hour hand right
    $pn.Dispose()

    # Inward arrow (small)
    $pn2 = Pn $White 1.3
    $g.DrawLine($pn2, 2.5, 13.0, 3.5, 13.0)
    ArrowHead $g $wh 4.0 13.0 1.0 0.0 2.5
    $pn2.Dispose()

    $wh.Dispose(); $dk.Dispose()
}

# ── gaze_icon (looking out — eye with outward arrow) ─────────────────────────
Make-Icon "gaze_icon" {
    param($g)
    Bg $g $Org
    $wh = SBr $White
    $dk = SBr $BOr

    # Eye centered-left
    FillEye $g $wh $dk 10.0 12.0 7.5 4.0

    # Outward arrow from eye → right
    $pn = Pn $White 1.8
    $g.DrawLine($pn, 18.0, 12.0, 21.5, 12.0)
    ArrowHead $g $wh 22.0 12.0 1.0 0.0 3.5
    $pn.Dispose()

    $wh.Dispose(); $dk.Dispose()
}

# ── dyngaze_icon (dynamic gaze — eye + outward arrow + clock) ────────────────
Make-Icon "dyngaze_icon" {
    param($g)
    Bg $g $Org
    $wh = SBr $White
    $dk = SBr $BOr

    # Smaller eye
    FillEye $g $wh $dk 9.0 14.0 6.0 3.5

    # Clock top-right
    $g.FillEllipse($wh, 14.5, 2.5, 8.0, 8.0)
    $g.FillEllipse($dk, 15.5, 3.5, 6.0, 6.0)
    $pn = Pn $White 1.3
    $g.DrawLine($pn, 18.5, 6.5, 18.5, 4.5)
    $g.DrawLine($pn, 18.5, 6.5, 20.3, 6.5)
    $pn.Dispose()

    # Outward arrow
    $pn2 = Pn $White 1.5
    $g.DrawLine($pn2, 16.0, 14.0, 21.0, 14.0)
    ArrowHead $g $wh 21.5 14.0 1.0 0.0 3.0
    $pn2.Dispose()

    $wh.Dispose(); $dk.Dispose()
}

# ═════════════════════════════════════════════════════════════════════════════
# 2_FORMATION (green)
# ═════════════════════════════════════════════════════════════════════════════

# ── asymmetry_icon (E large, G small — unequal triangles) ────────────────────
Make-Icon "asymmetry_icon" {
    param($g)
    Bg $g $Green
    $wh  = SBr $White
    $pnW = Pn $White 1.5
    $pnD = Pn $BGr   1.5

    # Large triangle = E (left, filled white)
    $ptsBig = [System.Drawing.PointF[]]@(
        (Ptf  2.0 20.0), (Ptf 12.0 20.0), (Ptf  7.0  4.0)
    )
    $g.FillPolygon($wh, $ptsBig)
    $g.DrawPolygon($pnD,$ptsBig)

    # Small triangle = G (right, outline only)
    $ptsSmall = [System.Drawing.PointF[]]@(
        (Ptf 13.0 20.0), (Ptf 21.0 20.0), (Ptf 17.0 10.0)
    )
    $pnW2 = Pn $White 1.8
    $g.DrawPolygon($pnW2, $ptsSmall)
    $pnW2.Dispose()

    # "≠" mark between — just a crossed-equals: two lines with a slash
    $pnG = Pn (Col 255 255 100) 1.2
    $g.DrawLine($pnG, 11.5, 11.5, 14.5, 8.5)   # slash
    $pnG.Dispose()

    $wh.Dispose(); $pnW.Dispose(); $pnD.Dispose()
}

# ── dynamicasymmetry_icon (asymmetry + clock) ────────────────────────────────
Make-Icon "dynamicasymmetry_icon" {
    param($g)
    Bg $g $Green
    $wh  = SBr $White
    $dk  = SBr $BGr

    # Large triangle E (smaller version, left side)
    $ptsBig = [System.Drawing.PointF[]]@(
        (Ptf  2.0 20.0), (Ptf 11.0 20.0), (Ptf  6.5  7.0)
    )
    $g.FillPolygon($wh, $ptsBig)

    # Small triangle G (right-bottom)
    $pnW = Pn $White 1.8
    $ptsSmall = [System.Drawing.PointF[]]@(
        (Ptf 12.0 20.0), (Ptf 20.0 20.0), (Ptf 16.0 12.0)
    )
    $g.DrawPolygon($pnW,$ptsSmall)
    $pnW.Dispose()

    # Clock (top-right)
    $g.FillEllipse($wh, 14.0, 2.0, 9.0, 9.0)
    $g.FillEllipse($dk, 15.0, 3.0, 7.0, 7.0)
    $pn = Pn $White 1.3
    $g.DrawLine($pn, 18.5, 6.5, 18.5, 4.3)
    $g.DrawLine($pn, 18.5, 6.5, 20.5, 6.5)
    $pn.Dispose()

    $wh.Dispose(); $dk.Dispose()
}

# ═════════════════════════════════════════════════════════════════════════════
# 3_DISPLAY (purple)
# ═════════════════════════════════════════════════════════════════════════════

# ── displayconductor_icon (gradient color bar + eye) ─────────────────────────
Make-Icon "displayconductor_icon" {
    param($g)
    Bg $g $Purple

    # Gradient bar: blue → cyan → green → yellow → red
    $stops = @(
        @{ c=Col 0 80 220; x=1 },
        @{ c=Col 0 200 200; x=5 },
        @{ c=Col 60 180 60; x=9 },
        @{ c=Col 255 220 0; x=13 },
        @{ c=Col 255 80 0; x=17 },
        @{ c=Col 220 0 0; x=21 }
    )
    for($i=0;$i -lt ($stops.Count-1);$i++){
        $s=$stops[$i]; $e=$stops[$i+1]
        $lb = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
            (New-Object System.Drawing.PointF([float]$s.x, 0)),
            (New-Object System.Drawing.PointF([float]$e.x, 0)),
            $s.c, $e.c)
        $g.FillRectangle($lb, [float]$s.x, 15.0, [float]($e.x-$s.x+0.5), 6.0)
        $lb.Dispose()
    }

    # Eye (upper portion — the "conductor" watches the display)
    $wh = SBr $White
    $dk = SBr (Col 60 20 90)
    FillEye $g $wh $dk 12.0 8.0 7.0 4.0
    $wh.Dispose(); $dk.Dispose()
}

# ── reportexporter_icon (document + export arrow) ────────────────────────────
Make-Icon "reportexporter_icon" {
    param($g)
    Bg $g $Purple
    $wh = SBr $White
    $pn = Pn $White 1.4
    $pk = SBr $Purple

    # Document
    RndFill $g $wh 3.0 2.0 13.0 18.0 2
    # Folded corner
    $corner = [System.Drawing.PointF[]]@(
        (Ptf 11.0 2.0),(Ptf 16.0 2.0),(Ptf 16.0 7.0)
    )
    $g.FillPolygon($pk,$corner)
    # Data lines inside doc
    $pnPk = Pn $Purple 1.2
    $g.DrawLine($pnPk, 5.5, 9.0, 13.5, 9.0)
    $g.DrawLine($pnPk, 5.5,12.0, 13.5,12.0)
    $g.DrawLine($pnPk, 5.5,15.0, 10.0,15.0)
    $pnPk.Dispose()

    # Export arrow (right-bottom)
    $yel = SBr $Yellow
    $pnY = Pn $Yellow 1.8
    $g.DrawLine($pnY, 17.0, 14.0, 21.5, 14.0)
    $g.DrawLine($pnY, 21.5, 14.0, 21.5, 21.0)
    ArrowHead $g $yel 21.5 21.0 0.0 1.0 3.0
    $pnY.Dispose(); $yel.Dispose()

    $wh.Dispose(); $pn.Dispose(); $pk.Dispose()
}

# ═════════════════════════════════════════════════════════════════════════════
# 5_AUDIT (red)
# ═════════════════════════════════════════════════════════════════════════════

# ── vulnerabilitygrade_icon (shield + grade bars) ────────────────────────────
Make-Icon "vulnerabilitygrade_icon" {
    param($g)
    Bg $g $Red

    # Shield path
    $shield = [System.Drawing.PointF[]]@(
        (Ptf 12.0  2.0),
        (Ptf 21.0  6.0),
        (Ptf 21.0 14.0),
        (Ptf 12.0 22.0),
        (Ptf  3.0 14.0),
        (Ptf  3.0  6.0)
    )
    $wh = SBr $White
    $g.FillPolygon($wh,$shield)

    # Grade bars A→D (green/yellow/orange/red from top)
    $bars = @(
        @{c=(Col  60 180  60); y=5.5; w=12},
        @{c=(Col 200 200   0); y=8.5; w=10},
        @{c=(Col 240 120   0); y=11.5;w=8},
        @{c=(Col 220   0   0); y=14.5;w=6}
    )
    foreach($b in $bars){
        $br2=SBr $b.c
        $g.FillRectangle($br2,[float](12.0-$b.w/2.0),([float]$b.y),[float]$b.w,2.0)
        $br2.Dispose()
    }
    $wh.Dispose()
}

# ── deadzonefinder_icon (hatched zone + magnifier) ───────────────────────────
Make-Icon "deadzonefinder_icon" {
    param($g)
    Bg $g $Red

    # Hatched dead zone (upper-left)
    $pnH = Pn (Col 255 160 160) 1.2
    for($i=0;$i -le 12;$i+=3){
        $g.DrawLine($pnH,[float]$i,1.0,1.0,[float]$i)
        $g.DrawLine($pnH,[float]($i+1),13.0,13.0,[float]($i+1))
    }
    $pnH.Dispose()
    # Zone border
    $pnW = Pn $White 1.5
    $g.DrawRectangle($pnW, 1.5, 1.5, 11.0, 11.0)
    $pnW.Dispose()
    # X inside zone
    $pnX = Pn (Col 255 80 80) 1.8
    $g.DrawLine($pnX, 3.0, 3.0, 11.0,11.0)
    $g.DrawLine($pnX, 11.0, 3.0, 3.0,11.0)
    $pnX.Dispose()

    # Magnifying glass (lower-right)
    $pnMag = Pn $White 2.0
    $g.DrawEllipse($pnMag, 12.0, 12.0, 8.0, 8.0)
    $g.DrawLine($pnMag, 19.5, 19.5, 22.5, 22.5)
    $pnMag.Dispose()
}

# ── placementoptimizer_icon (location pin + sparkles) ────────────────────────
Make-Icon "placementoptimizer_icon" {
    param($g)
    Bg $g $Red
    $wh  = SBr $White
    $yel = SBr $Yellow

    # Pin body (teardrop): circle top + triangle bottom
    $g.FillEllipse($wh, 5.0, 2.0, 14.0, 14.0)
    # Teardrop point
    $pinPts = [System.Drawing.PointF[]]@(
        (Ptf  5.5 11.0),(Ptf 18.5 11.0),(Ptf 12.0 22.0)
    )
    $g.FillPolygon($wh,$pinPts)
    # Inner circle (colored = "found spot")
    $g.FillEllipse($yel, 8.5, 5.5, 7.0, 7.0)

    # Star sparkles around pin (4 short lines)
    $pnY = Pn $Yellow 1.5
    $g.DrawLine($pnY,  1.0, 4.0,  3.5, 4.0)   # left
    $g.DrawLine($pnY, 20.5, 4.0, 23.0, 4.0)   # right
    $g.DrawLine($pnY,  2.0, 1.5,  3.5, 3.0)   # top-left
    $g.DrawLine($pnY, 20.5, 3.0, 22.0, 1.5)   # top-right
    $pnY.Dispose()

    $wh.Dispose(); $yel.Dispose()
}

# ═════════════════════════════════════════════════════════════════════════════
# 6_FIELD3D (dark indigo)
# ═════════════════════════════════════════════════════════════════════════════

# ── visibilityfield_icon (voxel grid + rays from observer) ───────────────────
Make-Icon "visibilityfield_icon" {
    param($g)
    Bg $g $Indigo

    # 3×3 voxel grid dots — positions
    $cols = @(5.5, 12.0, 18.5)
    $rows = @(5.5, 12.0, 18.5)
    $observer = @{x=5.5; y=18.5}   # bottom-left observer

    # Draw rays first (yellow, behind dots)
    $pnRay = Pn (Col 255 210 50 180) 1.2
    foreach($cx in $cols){
        foreach($cy in $rows){
            if($cx -ne $observer.x -or $cy -ne $observer.y){
                $g.DrawLine($pnRay,[float]$observer.x,[float]$observer.y,[float]$cx,[float]$cy)
            }
        }
    }
    $pnRay.Dispose()

    # Draw voxel dots
    foreach($cx in $cols){
        foreach($cy in $rows){
            $isObs = ($cx -eq $observer.x -and $cy -eq $observer.y)
            if($isObs){
                $br2=SBr $Yellow
                $g.FillEllipse($br2,[float]($cx-3),[float]($cy-3),6.0,6.0)
                $br2.Dispose()
            } else {
                $br3=SBr $LBlue
                $g.FillEllipse($br3,[float]($cx-2.5),[float]($cy-2.5),5.0,5.0)
                $br3.Dispose()
            }
        }
    }
}

# ── temporaloverlay_icon (stacked time layers) ────────────────────────────────
Make-Icon "temporaloverlay_icon" {
    param($g)
    Bg $g $Indigo

    # 4 stacked horizontal bands representing time steps
    # Each band: slightly different color/width to show accumulation
    $layers = @(
        @{y=3.5;  w=20; a=80;  c=$LBlue },  # Union
        @{y=8.5;  w=16; a=120; c=(Col 120 200 240)},
        @{y=13.5; w=11; a=160; c=(Col 80 160 220)},
        @{y=18.5; w=6;  a=220; c=(Col 40 100 200)}   # Intersect (smallest)
    )
    foreach($l in $layers){
        $br2=SBr (Col $l.c.R $l.c.G $l.c.B $l.a)
        $g.FillRectangle($br2, [float](12.0-$l.w/2.0), [float]$l.y, [float]$l.w, 4.0)
        $br2.Dispose()
    }

    # Time arrow on right side (↓)
    $pnW = Pn $White 1.5
    $g.DrawLine($pnW, 21.5, 3.0, 21.5, 20.0)
    $wh2=SBr $White
    ArrowHead $g $wh2 21.5 20.5 0.0 1.0 3.0
    $pnW.Dispose(); $wh2.Dispose()
}

# ── subjectpressure_icon (person circle + converging pressure arrows) ─────────
Make-Icon "subjectpressure_icon" {
    param($g)
    Bg $g $Indigo

    # Radial gradient background (red glow from edges)
    $pgb = New-Object System.Drawing.Drawing2D.PathGradientBrush(
        [System.Drawing.PointF[]]@(
            (Ptf 0 0),(Ptf 24 0),(Ptf 24 24),(Ptf 0 24)
        )
    )
    $pgb.CenterPoint = New-Object System.Drawing.PointF(12,12)
    $pgb.CenterColor = $Indigo
    $pgb.SurroundColors = [System.Drawing.Color[]]@((Col 120 0 0))
    $g.FillRectangle($pgb, 0,0,24,24)
    $pgb.Dispose()

    # Subject circle (white)
    $wh = SBr $White
    $g.FillEllipse($wh, 7.5, 7.5, 9.0, 9.0)
    $wh.Dispose()

    # Person silhouette inside circle
    $dk = SBr $Indigo
    $g.FillEllipse($dk, 10.0, 9.5, 4.0, 4.0)   # head
    $g.FillRectangle($dk, 9.5, 13.0, 5.0, 2.5)  # body
    $dk.Dispose()

    # Pressure arrows inward (4 directions)
    $red = SBr $LRed
    $pnR = Pn $LRed 1.5
    # top
    $g.DrawLine($pnR, 12.0, 1.5, 12.0, 6.5)
    ArrowHead $g $red 12.0 7.5 0.0 1.0 3.0
    # bottom
    $g.DrawLine($pnR, 12.0, 22.5, 12.0, 18.5)
    ArrowHead $g $red 12.0 16.5 0.0 -1.0 3.0
    # left
    $g.DrawLine($pnR, 1.5, 12.0, 6.0, 12.0)
    ArrowHead $g $red 7.5 12.0 1.0 0.0 3.0
    # right
    $g.DrawLine($pnR, 22.5, 12.0, 18.0, 12.0)
    ArrowHead $g $red 16.5 12.0 -1.0 0.0 3.0
    $pnR.Dispose(); $red.Dispose()
}

# ── disparityfield_icon (split E blue / P red + delta symbol) ────────────────
Make-Icon "disparityfield_icon" {
    param($g)
    # Split background
    $bL=SBr (Col 20 60 160)
    $bR=SBr (Col 140 0 20)
    $g.FillRectangle($bL, 0,0,12,24)
    $g.FillRectangle($bR,12,0,12,24)
    $bL.Dispose(); $bR.Dispose()

    # Separator line + gap
    $pnGap = Pn (Col 255 255 255 160) 2.0
    $g.DrawLine($pnGap, 12.0, 2.0, 12.0, 22.0)
    $pnGap.Dispose()

    # "E" label left (field dots — 2×3 grid)
    $bl=SBr $LBlue
    foreach($row in @(4,9,14)){
        $g.FillEllipse($bl, 3.0, [float]$row, 3.5, 3.5)
        $g.FillEllipse($bl, 7.0, [float]$row, 3.5, 3.5)
    }
    $bl.Dispose()

    # "P" label right (pressure dots — denser)
    $rl=SBr $LRed
    foreach($row in @(4,9,14)){
        $g.FillEllipse($rl,13.0,[float]$row,3.5,3.5)
        $g.FillEllipse($rl,17.5,[float]$row,3.5,3.5)
    }
    $rl.Dispose()

    # Delta Δ symbol in center-bottom
    $wh=SBr $White
    $dPts=[System.Drawing.PointF[]]@(
        (Ptf 9.5 22.0),(Ptf 14.5 22.0),(Ptf 12.0 17.5)
    )
    $g.FillPolygon($wh,$dPts)
    $wh.Dispose()
}

# ── fieldvalidation_icon (scatter plot + regression line) ────────────────────
Make-Icon "fieldvalidation_icon" {
    param($g)
    Bg $g $Indigo

    # Axes
    $pnAx = Pn $LGray 1.0
    $g.DrawLine($pnAx, 3.0, 20.5, 22.0, 20.5)  # x-axis
    $g.DrawLine($pnAx, 3.0, 20.5,  3.0,  2.0)  # y-axis
    $pnAx.Dispose()

    # Scatter dots (white — V3 field values)
    $dots = @(
        @{x=5;y=17},{x=7;y=14},{x=9;y=12},{x=12;y=10},{x=15;y=7},{x=18;y=5}
    )
    $wh=SBr $White
    foreach($d in $dots){
        $g.FillEllipse($wh,[float]($d.x-1.5),[float]($d.y-1.5),3.0,3.0)
    }
    $wh.Dispose()

    # Regression line (yellow)
    $pnReg = Pn $Yellow 1.8
    $g.DrawLine($pnReg, 4.5, 18.5, 20.0, 3.5)
    $pnReg.Dispose()

    # Tick "r≈1" — too small for text, show checkmark instead
    $pnCk = Pn (Col 100 255 100) 1.8
    $g.DrawLine($pnCk, 17.0, 18.0, 19.0, 21.0)
    $g.DrawLine($pnCk, 19.0, 21.0, 22.0, 16.0)
    $pnCk.Dispose()
}

Write-Host ""
Write-Host "Done. 19 icons saved to Resources/"
