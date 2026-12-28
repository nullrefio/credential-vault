@echo off
setlocal enabledelayedexpansion

REM =====================================================================
REM  Create (or re-create) the narration audio for the demo video.
REM  Writes demo\audio\Walkthrough-<scene>.wav for the one video in demo\voiceover.json.
REM
REM    make-demo-voice.bat            Real voice: Gemini "Kore" through your gcloud login (see below).
REM                                   Only makes files that are missing, so after you edit one line
REM                                   in voiceover.json delete its .wav (or use /redo) and run again.
REM    make-demo-voice.bat /redo      Deletes every .wav in demo\audio first, then makes them all again.
REM    make-demo-voice.bat /check     Only prints the words-per-second table (no login, no cost).
REM    make-demo-voice.bat /key       Placeholder voice: the API key in C:\keys\gemini-tts.txt.
REM
REM  Why two ways in: the API key in C:\keys\gemini-tts.txt can only use the Chirp 3 HD voice
REM  of the same name (a stand-in that sounds different). The Gemini voice used for the other
REM  Nullref videos needs a Google login on the voice project, so the default is to log in with
REM  gcloud. The key is only used with /key, and files made that way are wiped and remade
REM  the next time you run this file without /key.
REM
REM  Needs: Node 22, the Google Cloud CLI (gcloud) for the default mode, and a Google account that
REM  can use the project below. Afterwards run:  cd demo  &  npm run render
REM  (and copy-demo-video.bat to publish the new video).
REM =====================================================================
set DEMO=%~dp0demo
set KEYFILE=C:\keys\gemini-tts.txt
set PROJECT=cosmic-dialect-512206-p1
set MODE=gemini
set REDO=

for %%a in (%*) do (
  if /I "%%a"=="/key" set MODE=key
  if /I "%%a"=="/redo" set REDO=1
  if /I "%%a"=="/check" set MODE=check
)

where node >nul 2>&1
if errorlevel 1 (
  echo *** Node is not installed or not on PATH. Install Node 22 first.
  goto :error
)

if not exist "%DEMO%\node_modules" (
  echo === Installing the demo tools (first run only) ===
  pushd "%DEMO%"
  call npm install
  if errorlevel 1 (popd & goto :error)
  popd
)

if "%MODE%"=="check" (
  pushd "%DEMO%"
  call npm run tts:check
  popd
  goto :eof
)

if "%MODE%"=="key" goto :usekey

REM ---- Gemini voice: sign in with gcloud ---------------------------------
where gcloud >nul 2>&1
if errorlevel 1 (
  echo *** gcloud is not installed or not on PATH.
  echo     Install the Google Cloud CLI from https://cloud.google.com/sdk/docs/install,
  echo     open a NEW terminal, and run this again. Or run with /key for the placeholder voice.
  goto :error
)
REM The Gemini voice must not see an API key, or the script drops to the placeholder voice.
set "GOOGLE_TTS_API_KEY="
set "GEMINI_API_KEY="

set ACCOUNT=
for /f "delims=" %%a in ('gcloud auth list --filter^=status:ACTIVE "--format=value(account)" 2^>nul') do set "ACCOUNT=%%a"
if "!ACCOUNT!"=="" (
  echo === Not signed in to Google. A browser window opens: sign in with the account that can use project %PROJECT% ===
  call gcloud auth login
  if errorlevel 1 goto :error
) else (
  echo Signed in to Google as !ACCOUNT!
)
call gcloud auth print-access-token >nul 2>&1
if errorlevel 1 (
  echo === The saved login has expired. Signing in again ===
  call gcloud auth login
  if errorlevel 1 goto :error
)
goto :run

REM ---- Placeholder voice: the API key file --------------------------------
:usekey
if not exist "%KEYFILE%" (
  echo *** %KEYFILE% not found.
  goto :error
)
set "GOOGLE_TTS_API_KEY="
set /p GOOGLE_TTS_API_KEY=<"%KEYFILE%"
if "!GOOGLE_TTS_API_KEY!"=="" (
  echo *** %KEYFILE% is empty.
  goto :error
)
echo.
echo *** /key makes the PLACEHOLDER voice (Chirp 3 HD), not Gemini Kore. ***
echo.

:run
if defined REDO (
  echo === /redo: deleting every .wav in demo\audio ===
  del /Q "%DEMO%\audio\*.wav" >nul 2>&1
)

pushd "%DEMO%"
echo.
echo === Pacing check (words per second; fix any line marked TOO FAST in voiceover.json) ===
call npm run tts:check
echo.
echo === Making the voice files (about 1 second each; files that already exist are kept) ===
call npm run tts
if errorlevel 1 (popd & goto :error)
popd

echo.
echo === Voice files are in %DEMO%\audio ===
echo Next: cd demo  ^&  npm run render      then copy-demo-video.bat to publish the walkthrough.
exit /b 0

:error
echo.
echo *** VOICE CREATION FAILED - see the error above ***
exit /b 1
