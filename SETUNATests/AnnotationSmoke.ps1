$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms
$assembly = [Reflection.Assembly]::LoadFrom((Resolve-Path 'publish/AnyCPU/P-SETUNA.exe'))
$resolver = $assembly.GetType('SETUNA.Program').GetMethod('ResolveLibrary',[Reflection.BindingFlags]'NonPublic,Static')
$handler = [Delegate]::CreateDelegate([ResolveEventHandler], $resolver)
[AppDomain]::CurrentDomain.add_AssemblyResolve($handler)
foreach ($name in 'Newtonsoft.Json','Svg','TgaLib','System.Drawing.PSD') {
    $lib = [Reflection.Assembly]::Load($name)
    if ($lib.Location) { throw "External dependency: $name" }
}
$flags = [Reflection.BindingFlags]'Instance,NonPublic,Public'
$editorType = $assembly.GetType('SETUNA.Main.AnnotationEditor')
$kind = $assembly.GetType('SETUNA.Main.MarkTool')
function Invoke-EditorMethod($name, [object[]]$values = @()) {
    $editorType.GetMethod($name, $flags).Invoke($editor, $values)
}
function Select-MarkTool($name) {
    Invoke-EditorMethod Choose @([Enum]::Parse($kind, $name))
}
function Invoke-MarkDrag($x, $y, $toX, $toY) {
    Invoke-EditorMethod OnMouseDown @([Windows.Forms.MouseEventArgs]::new('Left',1,$x,$y,0))
    Invoke-EditorMethod OnMouseMove @([Windows.Forms.MouseEventArgs]::new('Left',1,$toX,$toY,0))
    Invoke-EditorMethod OnMouseUp @([Windows.Forms.MouseEventArgs]::new('Left',1,$toX,$toY,0))
}
function Send-EditorKey([Windows.Forms.Keys]$key) {
    if (!(Invoke-EditorMethod ProcessCmdKey @([Windows.Forms.Message]::new(), $key))) { throw "Unhandled $key" }
}
function Assert-Pixel($x, $y, $red) {
    $image = Invoke-EditorMethod Render
    try {
        if (($image.GetPixel($x,$y).R -gt 170) -ne $red) { throw "Unexpected pixel $x $y" }
    } finally { $image.Dispose() }
}
$source = [Drawing.Bitmap]::new(1024,720)
$graphics = [Drawing.Graphics]::FromImage($source)
$graphics.Clear([Drawing.Color]::Navy)
$graphics.Dispose()
$screen = [Drawing.Rectangle]::new(0,0,1024,720)
$crop = [Drawing.Rectangle]::new(100,100,600,400)
$editor = [Activator]::CreateInstance($editorType, @($source,$screen,$crop,$null))
try {
    $options = [SETUNA.Main.Option.SetunaOption]::GetDefaultOption()
    if ($options.Setuna.AnnotateCapture) { throw 'Quick mode disabled' }
    $hex = [SETUNA.Main.Magnifier].GetMethod('Hex',[Reflection.BindingFlags]'Static,NonPublic').Invoke($null,@([Drawing.Color]::FromArgb(0,12,254)))
    if ($hex -ne '#000CFE') { throw 'HEX format' }
    $textMark = [Activator]::CreateInstance($assembly.GetType('SETUNA.Main.Annotation'))
    $textMark.Tool = [Enum]::Parse($kind, '文字')
    $textMark.Text = "测试文字`nSETUNA"
    $textMark.Color = [Drawing.Color]::Red
    $textMark.FontSize = 24
    $textMark.Stroke = 2
    $textMark.Measure()
    if ($textMark.Bounds.Height -lt 40) { throw 'Chinese multiline layout' }
    $sample = [Drawing.Bitmap]::new(200,100)
    $canvas = [Drawing.Graphics]::FromImage($sample)
    $textMark.Draw($canvas,$source)
    $canvas.Dispose()
    $sample.Dispose()
    Invoke-MarkDrag 130 130 230 230
    Assert-Pixel 30 50 $true
    Send-EditorKey 'Control,Z'
    Assert-Pixel 30 50 $false
    Send-EditorKey 'Control,Y'
    Assert-Pixel 30 50 $true
    # Drag a completed shape directly without switching tools.
    Invoke-MarkDrag 140 140 150 150
    Assert-Pixel 40 50 $true
    Invoke-MarkDrag 240 240 300 300
    Assert-Pixel 200 100 $true
    Send-EditorKey Delete
    Assert-Pixel 200 100 $false
    foreach ($tool in '圆形','箭头','画笔','马赛克','序号') {
        Select-MarkTool $tool
        Invoke-MarkDrag 200 200 330 330
        Invoke-MarkDrag 265 265 275 275
        $output = Invoke-EditorMethod Render
        $output.Dispose()
        Send-EditorKey Delete
    }
    Select-MarkTool 矩形
    Invoke-MarkDrag 150 140 280 260
    Invoke-MarkDrag 150 140 130 120
    Assert-Pixel 30 50 $true
    Select-MarkTool 选区
    Invoke-MarkDrag 700 500 630 410
    if ($editor.Crop.Width -ne 530 -or $editor.Crop.Height -ne 310) { throw 'Crop' }
    $preview = [Drawing.Bitmap]::new(1024,720)
    $editor.DrawToBitmap($preview,$screen)
    $preview.Dispose()
    if ($source.GetPixel(130,150).R -ne 0) { throw 'Source modified' }
    $scrap = [SETUNA.Main.ScrapBase]::new()
    Invoke-EditorMethod ApplyTo @($scrap)
    if ($scrap.Image.Width -ne 530 -or $scrap.Image.Height -ne 310) { throw 'Output size' }
    $scrap.Location = [Drawing.Point]::new(100,100)
    $press = [Windows.Forms.MouseEventArgs]::new('Left',1,10,10,0)
    $move = [Windows.Forms.MouseEventArgs]::new('Left',1,50,35,0)
    $scrap.GetType().GetMethod('OnMouseDown',$flags).Invoke($scrap,@($press))
    $scrap.GetType().GetMethod('OnMouseMove',$flags).Invoke($scrap,@($move))
    $scrap.GetType().GetMethod('OnMouseUp',$flags).Invoke($scrap,@($move))
    if ($scrap.Left -ne 140 -or $scrap.Top -ne 125) { throw 'Pinned drag' }
    $style = $options.FindStyle($options.Scrap.WClickStyleID)
    if (!$style) { throw 'Double click binding' }
    if ($env:SETUNA_TEST_WINDOWS -eq '1') {
        $main = [SETUNA.Mainform]::new()
        $main.optSetuna = $options
        $settings = [SETUNA.Main.Option.OptionForm]::new($options)
        $choice = $settings.GetType().GetField('annotationKey',$flags).GetValue($settings)
        if ($choice.SelectedItem -ne [Windows.Forms.Keys]::E) { throw 'Shortcut' }
        $settings.Dispose()
        $captureType = $assembly.GetType('SETUNA.Main.CaptureForm')
        $captureType.GetField('targetScreen',[Reflection.BindingFlags]'Static,NonPublic').SetValue($null,[Windows.Forms.Screen]::PrimaryScreen)
        $captureType::ImgSnap = $source.Clone()
        $sampled = [SETUNA.Main.Magnifier].GetMethod('Sample',[Reflection.BindingFlags]'Static,NonPublic').Invoke($null,@([Drawing.Point]::new(32,64)))
        if ($sampled.ToArgb() -ne [Drawing.Color]::Navy.ToArgb()) { throw 'Sample' }
        $captureType::ImgSnap = $null
        $scrap.Manager = [SETUNA.Main.ScrapBook]::new($main)
        $scrap.Initialized = $true
        $scrap.Show()
        $scrap.GetType().GetMethod('OnMouseDoubleClick',$flags).Invoke($scrap,@($press))
        $scrap.ApplyStyleItem($null,[EventArgs]::Empty)
        $small = $scrap.StyleForm
        if (!$small.Visible -or $scrap.Visible) { throw 'Compact' }
        $small.GetType().GetMethod('OnDoubleClick',$flags).Invoke($small,@([EventArgs]::Empty))
        if (!$scrap.Visible -or $scrap.StyleForm) { throw 'Restore' }
        $editor.Show()
        $bar = $editor.Controls[0]
        if (!$bar.Visible -or $bar.Right -gt $editor.Width -or $bar.Bottom -gt $editor.Height) { throw 'Toolbar' }
        $editor.Hide()
        $main.Dispose()
        'PASS: main form, options, sample, compact, restore, toolbar'
    }
    $scrap.Dispose()
    'PASS: quick default, HEX, crop, drawing, undo/redo, move, resize, delete, preview, original pinned output, drag and double-click binding'
} finally {
    $editor.Dispose()
    $source.Dispose()
}
