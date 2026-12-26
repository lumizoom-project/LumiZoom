<p align="center">
  <img src="lumizoom-logo-horizontal.svg" alt="LumiZoom" width="520">
</p>

# LumiZoom

**Polski** · [English](README.md)

LumiZoom to bezpłatna lupa ekranowa dla Windows. Jednym skrótem powiększysz cały pulpit, przeczytasz drobny tekst pod kursorem i wrócisz do poprzedniego widoku. Program powstał z myślą o osobach słabowidzących i starszych użytkownikach komputerów.

**[Pobierz LumiZoom RC6.2 dla Windows x64](https://github.com/lumizoom-project/LumiZoom/releases/download/v1.0.0-rc.6.2/LumiZoom-RC6.2-Setup-x64.exe)** · [Informacje o wydaniu](https://github.com/lumizoom-project/LumiZoom/releases/tag/v1.0.0-rc.6.2) · [Suma SHA-256](https://github.com/lumizoom-project/LumiZoom/releases/download/v1.0.0-rc.6.2/SHA256SUMS.txt)

Wydanie przedpremierowe **1.0.0.18** dla Windows 10 od wersji 1809 i Windows 11. Instalator zawiera środowisko .NET. Instaluje program na koncie bieżącego użytkownika bez uprawnień administratora, UIAccess i dodawania certyfikatów.

Przed aktualizacją kliknij prawym przyciskiem ikonę LumiZoom obok zegara i wybierz **Zamknij**. Zainstaluj RC6.2 w miejsce RC6. Zachowasz zapisane skróty i profile RC6.

## Co zmienia RC6.2

Na jednym monitorze możesz przesuwać mysz od dolnej krawędzi do zegara i nadal widzieć datę. Obraz zaczyna się przesuwać, kiedy wskaźnik dotrze do środka powiększonego widoku. Każda oś działa niezależnie.

W tym trybie LumiZoom rysuje własną strzałkę nad punktem kliknięcia. Przy kilku monitorach lub gdy Windows nie pozwala wyświetlić strzałki, program używa dotychczasowego śledzenia z RC6.1. Film poniżej pokazuje wcześniejsze wydanie RC6.

## LumiZoom RC6 w działaniu

https://github.com/user-attachments/assets/b8b04b4b-bf0e-4753-a0a7-08c70d930c16

**25 sekund · [English](README.md#see-lumizoom-rc6-in-action) · [Wydanie RC6.2](https://github.com/lumizoom-project/LumiZoom/releases/tag/v1.0.0-rc.6.2)**

Pulpit powiększa się do 200%. Kiedy przesuwasz kursor między zdjęciami, obraz podąża za nim. Ponowne naciśnięcie tego samego skrótu przywraca widok całego pulpitu. W filmie zobaczysz też, jak podświetlić kursor i przełączyć motyw z jasnego na ciemny.

Na potrzeby filmu ustawiliśmy **Ctrl + F8**. Domyślny skrót w RC6 to **Ctrl + Alt + Shift + 9**. Możesz go zmienić w zakładce **Sterowanie**.

## Jak włączyć autostart

1. Otwórz LumiZoom z menu Start. Jeśli ikona jest już obok zegara, kliknij ją prawym przyciskiem i wybierz **Opcje…**.
2. W sekcji **Sterowanie** włącz **Uruchamiaj razem z Windows** i kliknij **Zapisz**.
3. Po kolejnym zalogowaniu ikona pojawi się obok zegara. Pulpit pozostanie w zwykłej skali, dopóki nie użyjesz skrótu.

Autostart jest domyślnie wyłączony. Aby go wyłączyć, przestaw przełącznik z powrotem i kliknij **Zapisz**. **Anuluj** pozostawia poprzednie ustawienie. Jeśli Windows blokuje start, sprawdź **Ustawienia → Aplikacje → Autostart**.

![Sterowanie w RC6.2 z wyłączonym przełącznikiem Uruchamiaj razem z Windows](docs/rc6/controls-pl.png)

## Przydatne funkcje

- Domyślne powiększenie to 200%. Skrót **Ctrl + Alt + Shift + 9** przełącza widok w obie strony. **Esc** natychmiast kończy powiększenie.
- Do zmiany skali możesz przypisać kółko lub przyciski myszy. Własne profile znajdziesz w menu ikony obok zegara.
- Dostosuj kolor i przezroczystość podświetlenia kursora, motyw oraz rozmiar tekstu. Interfejs jest dostępny w ośmiu językach.

RC6.2 jest przeznaczony do obsługi myszą i klawiaturą. Powiększenie zmienia obraz, a fizyczny obszar kliknięcia pozostaje tej samej wielkości. Obsługa dotyku i pióra pozostaje poza zakresem tej wersji.

## Pobieranie i podpis

Instalator jest niepodpisany. Windows może wyświetlić ostrzeżenie SmartScreen. Pozostaw zabezpieczenia systemu włączone. Pobieraj pliki ze [strony wydań](https://github.com/lumizoom-project/LumiZoom/releases). Sumę pliku możesz sprawdzić w PowerShell poleceniem `Get-FileHash .\LumiZoom-RC6.2-Setup-x64.exe -Algorithm SHA256` i porównać z [SHA256SUMS.txt](https://github.com/lumizoom-project/LumiZoom/releases/download/v1.0.0-rc.6.2/SHA256SUMS.txt).

[Historia zmian](CHANGELOG.md) · [Poprzednie wydanie RC6.1](https://github.com/lumizoom-project/LumiZoom/releases/tag/v1.0.0-rc.6.1) · [Zgłoś problem](https://github.com/lumizoom-project/LumiZoom/issues)

## Budowanie wersji RC6.2

1. Pobierz [kod oznaczony tagiem v1.0.0-rc.6.2](https://github.com/lumizoom-project/LumiZoom/tree/v1.0.0-rc.6.2). Użyj .NET SDK 10.0.405, PowerShell 7 i Inno Setup 7.1.1 x64.
2. Uruchom `dotnet publish LumiZoom.csproj -c Release -r win-x64 --self-contained true -o app-publish`.
3. Skorzystaj ze skryptu `packaging/rc6-setup/Build-Setup.ps1` zgodnie z [procedurą w GitHub Actions](https://github.com/lumizoom-project/LumiZoom/blob/v1.0.0-rc.6.2/.github/workflows/rc6-setup-test.yml). Skrypt `LumiZoom.iss` w katalogu głównym dotyczy starszej wersji.

## Prywatność

LumiZoom nie zawiera telemetrii, analityki, reklam ani obowiązkowych kont internetowych. Zobacz [Politykę prywatności](PRIVACY.pl.md).

## Autor i kontakt

**Łukasz Kuczek** · [lumizoom.project@gmail.com](mailto:lumizoom.project@gmail.com)

## Licencja

LumiZoom jest udostępniany na zasadach [licencji MIT](LICENSE).
