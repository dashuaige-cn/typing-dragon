@echo off
setlocal
cd /d "%~dp0"
set "TYPING_DRAGON_CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%TYPING_DRAGON_CSC%" set "TYPING_DRAGON_CSC=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
"%TYPING_DRAGON_CSC%" /nologo /codepage:65001 /target:winexe /optimize+ /out:TypingDragon.exe /r:System.Drawing.dll /r:System.Windows.Forms.dll /resource:DragonBody.png /resource:DragonTyping.gif /resource:DragonFast.png Program.cs PetWindow.cs LayerSurface.cs RawInput.cs Pose.cs DragonArt.cs TypingGif.cs PetChecks.cs
exit /b %errorlevel%
