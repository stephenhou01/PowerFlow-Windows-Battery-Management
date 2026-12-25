param([string]$Save,[string]$Window='PowerFlow',[int]$X=-1,[int]$Y=-1,[int]$DragTo=-1,[string]$Key,[int]$Delay=300)
Add-Type -AssemblyName System.Drawing
if (-not ('PFWin' -as [type])) {
Add-Type -TypeDefinition @"
using System;
using System.Runtime.InteropServices;
public class PFWin {
 [DllImport("user32.dll")]public static extern IntPtr SetThreadDpiAwarenessContext(IntPtr mode);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]public static extern IntPtr FindWindow(string cls,string name);
 [DllImport("user32.dll")]public static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll")]public static extern bool GetWindowRect(IntPtr h,[Out]int[] rect);
 [DllImport("user32.dll")]public static extern bool PrintWindow(IntPtr h,IntPtr dc,int flags);
 [DllImport("user32.dll")]public static extern IntPtr SendMessage(IntPtr h,int id,int wp,int lp);
 [DllImport("user32.dll")]public static extern uint GetDpiForWindow(IntPtr h);
}
"@
}
$old=[PFWin]::SetThreadDpiAwarenessContext([IntPtr](-4))
try {
$h=[PFWin]::FindWindow([NullString]::Value,$Window)
if(!$h -or ![PFWin]::IsWindowVisible($h)) { Write-Output "Window is hidden or absent ($Window)";return }
$r=[int[]]::new(4)
$null=[PFWin]::GetWindowRect($h,$r)
$w=$r[2]-$r[0];$height=$r[3]-$r[1]
Write-Output "$Window ($w x $height) ($($r[0]),$($r[1])) DPI $([PFWin]::GetDpiForWindow($h))"
if($X -ge 0){
  $scale=$w/372
  if($Window -eq 'PowerFlow Mini'){$scale=$w/259}
  $pt=([int]($Y*$scale) -shl 16) -bor [int]($X*$scale)
  $null=[PFWin]::SendMessage($h,513,1,$pt)
  if($DragTo -ge 0){
    $yPx=[int]($Y*$scale)
    for($j=1;$j -le 16;$j++){
      $xPx=[int](($X+($DragTo-$X)*$j/16)*$scale)
      $pt=($yPx -shl 16) -bor $xPx
      $null=[PFWin]::SendMessage($h,512,1,$pt)
      Start-Sleep -Milliseconds 13
    }
  }
  $null=[PFWin]::SendMessage($h,514,0,$pt)
}
if ($Key) {
  Add-Type -AssemblyName System.Windows.Forms
  $null=[PFWin]::SendMessage($h,256,[int][Windows.Forms.Keys]$Key,0)
  $null=[PFWin]::SendMessage($h,257,[int][Windows.Forms.Keys]$Key,0)
}
if ($Save){
  Start-Sleep -Milliseconds $Delay
  $b=[Drawing.Bitmap]::new($w,$height)
  $g=[Drawing.Graphics]::FromImage($b)
  $dc=$g.GetHdc()
  $ok=[PFWin]::PrintWindow($h,$dc,2)
  $g.ReleaseHdc($dc)
  if(!$ok){throw 'PrintWindow failed'}
  $b.Save([IO.Path]::GetFullPath($Save),[Drawing.Imaging.ImageFormat]::Png)
  $g.Dispose();$b.Dispose()
}
}finally{$null=[PFWin]::SetThreadDpiAwarenessContext($old)}
