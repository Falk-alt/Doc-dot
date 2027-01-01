' DocDot : depose le clic droit pour l'application residente et la demarre si besoin. Aucune fenetre.
Set sh = CreateObject("WScript.Shell")
Set fso = CreateObject("Scripting.FileSystemObject")
base = fso.GetParentFolderName(WScript.ScriptFullName)
ps = "powershell.exe -NoProfile -ExecutionPolicy Bypass -File """ & base & "\DocDot.ps1"""

If WScript.Arguments.Count = 2 Then
    ' La palette de couleurs doit s'ouvrir au premier plan : elle a son propre lancement.
    If WScript.Arguments(0) = "choisir" Then sh.Run ps & " choisir """ & WScript.Arguments(1) & """", 0, False
End If

demande = False
If WScript.Arguments.Count > 0 Then demande = (WScript.Arguments(0) <> "choisir")
If demande Then
    file = base & "\file"
    If Not fso.FolderExists(file) Then fso.CreateFolder file
    Randomize
    nom = file & "\" & Right("0000000000" & CLng(DateDiff("s", DateSerial(2027, 1, 1), Now)), 10) & "-" & Right("000" & CLng((Timer - Int(Timer)) * 999), 3) & "-" & CLng(Rnd * 1000000)
    Set f = fso.CreateTextFile(nom & ".tmp", True, True)
    For i = 0 To WScript.Arguments.Count - 1
        f.WriteLine WScript.Arguments(i)
    Next
    f.Close
    fso.MoveFile nom & ".tmp", nom & ".ask"
End If

' Le verrou ne peut pas etre supprime tant que l'application tourne.
vivant = False
verrou = base & "\agent.lock"
If fso.FileExists(verrou) Then
    On Error Resume Next
    fso.DeleteFile verrou, True
    vivant = (Err.Number <> 0)
    Err.Clear
    On Error Goto 0
End If
If Not vivant Then sh.Run ps & " agent", 0, False
