Add-Type -AssemblyName System.Drawing

$size = 256
$bmp = New-Object System.Drawing.Bitmap($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$g.Clear([System.Drawing.Color]::FromArgb(5, 12, 38))

function New-RoundRectPath([float]$x,[float]$y,[float]$w,[float]$h,[float]$r) {
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $r * 2
    $p.AddArc($x,$y,$d,$d,180,90)
    $p.AddArc(($x+$w-$d),$y,$d,$d,270,90)
    $p.AddArc(($x+$w-$d),($y+$h-$d),$d,$d,0,90)
    $p.AddArc($x,($y+$h-$d),$d,$d,90,90)
    $p.CloseFigure()
    return $p
}

# Glowing cyan shield
$shield = New-Object System.Drawing.Drawing2D.GraphicsPath
$pts = [System.Drawing.Point[]]@(
    (New-Object System.Drawing.Point(128,12)),
    (New-Object System.Drawing.Point(226,48)),
    (New-Object System.Drawing.Point(216,151)),
    (New-Object System.Drawing.Point(128,241)),
    (New-Object System.Drawing.Point(40,151)),
    (New-Object System.Drawing.Point(30,48))
)
$shield.AddPolygon($pts)
$sb = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
    (New-Object System.Drawing.Rectangle(24,12,208,232)),
    [System.Drawing.Color]::FromArgb(0,225,255),
    [System.Drawing.Color]::FromArgb(0,105,255),
    [System.Drawing.Drawing2D.LinearGradientMode]::ForwardDiagonal
)
$g.FillPath($sb,$shield)

# Inner navy shield
$inner = New-Object System.Drawing.Drawing2D.GraphicsPath
$innerPts = [System.Drawing.Point[]]@(
    (New-Object System.Drawing.Point(128,34)),
    (New-Object System.Drawing.Point(205,62)),
    (New-Object System.Drawing.Point(197,143)),
    (New-Object System.Drawing.Point(128,215)),
    (New-Object System.Drawing.Point(59,143)),
    (New-Object System.Drawing.Point(51,62))
)
$inner.AddPolygon($innerPts)
$g.FillPath((New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(8,20,65))),$inner)

# Browser window
$win = New-RoundRectPath 57 75 142 112 17
$g.FillPath((New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(245,250,255))),$win)
$g.FillRectangle((New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(22,65,160))),57,111,142,76)
foreach ($dot in @(@(73,91,255,72,72),@(87,91,255,195,45),@(101,91,35,220,110))) {
    $brush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb($dot[2],$dot[3],$dot[4]))
    $g.FillEllipse($brush,$dot[0],$dot[1],8,8)
}
$g.FillPath((New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(165,190,235))), (New-RoundRectPath 118 86 67 10 5))

# Checkmark
$checkPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(0,235,255),16)
$checkPen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
$checkPen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
$checkPen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round
$g.DrawLines($checkPen,[System.Drawing.Point[]]@(
    (New-Object System.Drawing.Point(91,145)),
    (New-Object System.Drawing.Point(116,166)),
    (New-Object System.Drawing.Point(163,125))
))

# Sparkle
$sp = New-Object System.Drawing.Pen([System.Drawing.Color]::White,5)
$sp.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
$sp.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
$g.DrawLine($sp,184,48,184,67)
$g.DrawLine($sp,175,57,193,57)

$bmp.Save("src/CleanBrowse/CleanBrowse-logo.png",[System.Drawing.Imaging.ImageFormat]::Png)
$hIcon = $bmp.GetHicon()
try {
    $icon = [System.Drawing.Icon]::FromHandle($hIcon)
    $stream = [System.IO.File]::Create("src/CleanBrowse/CleanBrowse.ico")
    try { $icon.Save($stream) } finally { $stream.Dispose() }
} finally {
    Add-Type -Name NativeMethods -Namespace Win32 -MemberDefinition '[System.Runtime.InteropServices.DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr hIcon);'
    [Win32.NativeMethods]::DestroyIcon($hIcon) | Out-Null
}
$g.Dispose()
$bmp.Dispose()
Write-Host "Generated CleanBrowse logo PNG and Windows icon."
