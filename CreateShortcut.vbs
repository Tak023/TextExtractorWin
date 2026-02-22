' CreateShortcut.vbs - Creates a desktop shortcut for TextExtractor
' Run this script after building the application
' Usage: Double-click or run: cscript CreateShortcut.vbs

Option Explicit

Dim WScriptShell, fso, scriptDir, exePath, iconPath, workingDir
Dim desktopPath, startMenuPath, shortcut
Dim possiblePaths, i

Set WScriptShell = CreateObject("WScript.Shell")
Set fso = CreateObject("Scripting.FileSystemObject")

' Get script directory
scriptDir = fso.GetParentFolderName(WScript.ScriptFullName)

' Search for the exe relative to the script directory
Dim searchPaths(1)
searchPaths(0) = fso.BuildPath(scriptDir, "dist\TextExtractorWin.exe")
searchPaths(1) = fso.BuildPath(scriptDir, "bin\Release\net8.0-windows10.0.26100.0\win-x64\TextExtractorWin.exe")

exePath = ""
For i = 0 To UBound(searchPaths)
    If fso.FileExists(searchPaths(i)) Then
        exePath = searchPaths(i)
        Exit For
    End If
Next

If exePath = "" Then
    MsgBox "Could not find TextExtractorWin.exe." & vbCrLf & vbCrLf & _
           "Searched:" & vbCrLf & _
           searchPaths(0) & vbCrLf & _
           searchPaths(1) & vbCrLf & vbCrLf & _
           "Please run CreateDist.ps1 or build the project first.", vbExclamation, "TextExtractor Shortcut"
    WScript.Quit 1
End If

' Get the full absolute path
exePath = fso.GetAbsolutePathName(exePath)
workingDir = fso.GetParentFolderName(exePath)

' Use the exe's embedded icon (set via ApplicationIcon in .csproj)
iconPath = exePath

' Create desktop shortcut
desktopPath = WScriptShell.SpecialFolders("Desktop")
Set shortcut = WScriptShell.CreateShortcut(desktopPath & "\TextExtractor.lnk")
shortcut.TargetPath = exePath
shortcut.WorkingDirectory = workingDir
shortcut.IconLocation = iconPath & ",0"
shortcut.Description = "TextExtractor - OCR text extraction for Windows 11"
shortcut.WindowStyle = 1  ' Normal window
shortcut.Save

' Create Start Menu shortcut
startMenuPath = WScriptShell.SpecialFolders("StartMenu") & "\Programs"
Set shortcut = WScriptShell.CreateShortcut(startMenuPath & "\TextExtractor.lnk")
shortcut.TargetPath = exePath
shortcut.WorkingDirectory = workingDir
shortcut.IconLocation = iconPath & ",0"
shortcut.Description = "TextExtractor - OCR text extraction for Windows 11"
shortcut.WindowStyle = 1  ' Normal window
shortcut.Save

MsgBox "Shortcuts created successfully!" & vbCrLf & vbCrLf & _
       "Desktop: " & desktopPath & "\TextExtractor.lnk" & vbCrLf & _
       "Start Menu: " & startMenuPath & "\TextExtractor.lnk" & vbCrLf & vbCrLf & _
       "Target: " & exePath & vbCrLf & _
       "Icon: " & iconPath, vbInformation, "TextExtractor Shortcut"

Set shortcut = Nothing
Set fso = Nothing
Set WScriptShell = Nothing
