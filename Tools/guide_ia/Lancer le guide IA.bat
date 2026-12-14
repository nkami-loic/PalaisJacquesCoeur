@echo off
rem Lance le serveur du guide IA (garder cette fenetre ouverte pendant la visite).
rem Prerequis : VoiceStudio ouvert, identifiants Claude (ant auth login ou ANTHROPIC_API_KEY).
cd /d "%~dp0..\.."
"C:\Users\loic\whisper-env\Scripts\python.exe" -I "%~dp0server.py" "%CD%"
pause
