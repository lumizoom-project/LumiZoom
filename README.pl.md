<p align="center">
  <img src="lumizoom-logo-horizontal.svg" alt="LumiZoom" width="520">
</p>

# LumiZoom

**Polski** · [English](README.md)

LumiZoom to bezpłatna lupa ekranowa typu live zoom dla systemu Windows, udostępniana jako otwarte oprogramowanie. Powstała przede wszystkim z myślą o osobach niedowidzących i starszych użytkownikach komputera, którzy potrzebują prostego powiększania całego pulpitu bez stale widocznego okna lupy.

## LumiZoom RC6 w działaniu

https://github.com/user-attachments/assets/b8b04b4b-bf0e-4753-a0a7-08c70d930c16

**25 sekund · [English](README.md#see-lumizoom-rc6-in-action) · [Wydanie RC6](https://github.com/lumizoom-project/LumiZoom/releases/tag/v1.0.0-rc.6)**

Pulpit powiększa się do 200%. Kiedy przesuwasz kursor między zdjęciami, obraz podąża za nim. Ponowne naciśnięcie tego samego skrótu przywraca widok całego pulpitu. W filmie zobaczysz też, jak podświetlić kursor i przełączyć motyw z jasnego na ciemny.

Na potrzeby filmu ustawiliśmy **Ctrl + F8**. Domyślny skrót w RC6 to **Ctrl + Alt + Shift + 9**. Możesz go zmienić w zakładce **Sterowanie**.

## Lupa ekranowa stworzona z myślą o codziennej dostępności

Niektóre narzędzia do powiększania ekranu są projektowane głównie z myślą o prezentacjach. Podczas codziennej pracy menu Windows może zostać powiększone drugi raz, przez co staje się trudne do odczytania i obsługi. LumiZoom powstał z myślą o osobach niedowidzących, które potrzebują wygodnej lupy do pracy przy komputerze. Zapewnia spójne powiększenie pulpitu, tak aby menu Start i pozostałe menu systemowe pozostawały czytelne.

## Najważniejsze możliwości

- płynne włączanie i wyłączanie powiększenia całego ekranu;
- ustalany poziom powiększenia;
- śledzenie kursora z opcją utrzymywania go na środku;
- regulowana szybkość śledzenia i czas animacji;
- opcjonalne kolorowe podświetlenie kursora z wyborem koloru i przezroczystości;
- zmieniany globalny skrót klawiaturowy;
- opcjonalne skróty przybliżania i oddalania: klawisze modyfikujące w połączeniu z kółkiem lub przyciskami myszy, gdy lupa jest włączona;
- nazwane profile powiększenia na górze menu otwieranego prawym przyciskiem myszy na ikonie LumiZoom;
- motyw jasny, ciemny albo zgodny z systemem;
- trzy wielkości czcionki interfejsu;
- wielojęzyczny interfejs;
- obsługa z zasobnika systemowego i domyślnie włączony autostart;
- awaryjne wyłączenie powiększenia klawiszem `Esc`;
- zabezpieczenie przed uruchomieniem kilku kopii programu.

## Zrzuty ekranu

Zrzuty pokazują wcześniejszy układ ustawień w wersji angielskiej. RC5 porządkuje ustawienia i dodaje opcjonalne skróty powiększania myszą.

<p align="center">
  <img src="store-listing/en-US/1366px/01-main.png" alt="Główne ustawienia powiększenia" width="48%">
  <img src="store-listing/en-US/1366px/02-cursor.png" alt="Ustawienia podświetlania kursora" width="48%">
</p>
<p align="center">
  <img src="store-listing/en-US/1366px/03-program.png" alt="Ustawienia programu i uruchamiania" width="48%">
  <img src="store-listing/en-US/1366px/04-appearance.png" alt="Ustawienia wyglądu" width="48%">
</p>
<p align="center">
  <img src="store-listing/en-US/1366px/05-about.png" alt="Informacje o LumiZoom" width="48%">
</p>

## Pobieranie

### [LumiZoom 1.0 RC5 dla Windows 10/11 (64-bit)](https://github.com/lumizoom-project/LumiZoom/releases/tag/v1.0.0-rc.5)

Zalecany instalator jest samowystarczalny i nie wymaga osobnej instalacji .NET.

- [Pobierz instalator RC5 (Windows x64)](https://github.com/lumizoom-project/LumiZoom/releases/download/v1.0.0-rc.5/LumiZoom-1.0-RC5-x64.exe)
- [Wszystkie wydania i starsze wersje](https://github.com/lumizoom-project/LumiZoom/releases)
- [Suma kontrolna SHA-256 dla RC5](https://github.com/lumizoom-project/LumiZoom/releases/download/v1.0.0-rc.5/SHA256SUMS.txt)
- [Historia zmian](CHANGELOG.md)

RC5 to publiczna wersja kandydująca. Przed instalacją zamknij LumiZoom. Instalator wymaga uprawnień administratora i nie ma publicznie zaufanego podpisu wydawcy. Osobno pyta o zgodę na utworzenie lokalnego certyfikatu i dodanie jego części publicznej do zaufanych certyfikatów głównych komputera (UIAccess). Nie importuje certyfikatu z innego komputera. Nie wyłączaj zabezpieczeń Windows.

## Polityka podpisywania kodu

Wydania są budowane z kodu źródłowego i skryptów budowania znajdujących się w tym repozytorium. Tagi wydań i sumy kontrolne publikujemy na GitHubie. Do czasu uzyskania publicznie zaufanego certyfikatu podpisu Windows może wyświetlać ostrzeżenie SmartScreen dla pobranych instalatorów. LumiZoom nie wymaga wyłączania zabezpieczeń Windows. Pytania dotyczące podpisu można zgłaszać w [GitHub Issues](https://github.com/lumizoom-project/LumiZoom/issues).

## Wymagania

- Windows 10 lub Windows 11, 64-bit;
- uprawnienia administratora podczas instalacji.

Instalator jest samowystarczalny i nie wymaga osobnej instalacji środowiska .NET.

Windows 7 nie jest obsługiwany przez obecną platformę aplikacji i używany interfejs powiększania wejścia.

## Domyślny skrót

`Ctrl + Alt + Shift + 9`

Można go zmienić w **Ustawienia → Główna**.

## Budowanie ze źródeł

1. Pobierz [kod źródłowy RC5](https://github.com/lumizoom-project/LumiZoom/tree/v1.0.0-rc.5) i zainstaluj .NET 8 SDK.
2. W katalogu głównym repozytorium uruchom `dotnet publish LumiZoom.csproj -c Release -r win-x64 --self-contained true -o app-publish`.
3. Skompiluj `LumiZoom.iss` za pomocą Inno Setup (do zbudowania RC5 użyto wersji 7.1.1).

## Prywatność

LumiZoom nie zawiera telemetrii, analityki, reklam ani obowiązkowych kont internetowych. Zobacz [Politykę prywatności](PRIVACY.pl.md).

## Autor i kontakt

Autor: **Łukasz Kuczek**.  
Kontakt: [lumizoom.project@gmail.com](mailto:lumizoom.project@gmail.com)

## Licencja

LumiZoom jest udostępniany na zasadach [licencji MIT](LICENSE).
