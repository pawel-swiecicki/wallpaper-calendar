# Kalendarz na tapecie

Mała aplikacja dla Windows, która rysuje kalendarz bieżącego miesiąca na wybranym obrazie i ustawia go jako tapetę pulpitu. Oryginalny plik pozostaje bez zmian.

![Okno aplikacji z podglądem tapety i listą szablonów](docs/okno.png)

## Co potrafi

- Osiem szablonów o różnym położeniu i układzie, z podglądem na wybranym obrazie.
- Widok jednego miesiąca, trzech miesięcy (poprzedni, bieżący i następny) albo całego roku.
- Obsługa wielu ekranów: jedna tapeta na wszystkich albo osobny obraz i szablon na każdym.
- Codzienne odświeżanie: zaznacza dzisiejszy dzień, a z nowym miesiącem rysuje nowy kalendarz.
- Polskie święta ustawowo wolne od pracy w osobnym kolorze, także ruchome.
- Lista świąt z datami i nazwami.
- Własne kolory tekstu, niedziel i świąt, sobót oraz tła, a także przezroczystość i rozmycie tła. Wybierak kolorów ma pipetę, która pobiera kolor z dowolnego miejsca na ekranie.

![Osiem szablonów kalendarza](docs/szablony.jpg)

## Pobieranie

Gotowy program `KalendarzNaTapecie.exe` jest na stronie [najnowszego wydania](https://github.com/pawel-swiecicki/wallpaper-calendar/releases/latest). Nie wymaga instalacji: zapisz go w stałym folderze i uruchom.

Plik nie jest podpisany cyfrowo, więc przy pierwszym uruchomieniu Windows może pokazać ostrzeżenie SmartScreen.

## Wymagania

- Windows 10 lub 11 (64-bitowy). Aplikacja była sprawdzana na Windows 11.
- [.NET 10](https://dotnet.microsoft.com/download/dotnet/10.0): do uruchamiania .NET Desktop Runtime (x64), a do budowania SDK.

## Budowanie

```powershell
git clone https://github.com/pawel-swiecicki/wallpaper-calendar.git
cd wallpaper-calendar
dotnet publish src -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -p:DebugType=none -o app
```

Gotowy program to `app\KalendarzNaTapecie.exe`.

## Używanie

1. Wybierz obraz przyciskiem albo przeciągnij go do okna.
2. Wybierz szablon, ekran, opcje i wygląd kalendarza.
3. Kliknij **Ustaw jako tapetę**. Dopiero wtedy zapisują się także opcje.

## Codzienne odświeżanie

Aplikacja nie działa w tle. Gdy opcja jest włączona, dodaje do Harmonogramu zadań Windows zadanie `KalendarzNaTapecie-<użytkownik>`, które uruchamia ją na chwilę po północy i po zalogowaniu.

- Nie przenoś ani nie usuwaj programu i oryginalnego obrazu. Jeśli je przeniesiesz, ustaw tapetę ponownie.
- Tapety zmienionej ręcznie w Windows odświeżanie nie nadpisuje.
- Żeby wyłączyć odświeżanie, odznacz opcję i ustaw tapetę ponownie na wszystkich ekranach. Zrób to także przed usunięciem programu, bo wtedy znika też zadanie.

Ustawienia, wygenerowane tapety i opis ostatniego błędu odświeżania (`ostatni-blad.txt`) są w folderze `%LOCALAPPDATA%\KalendarzNaTapecie`.

## Własny szablon

Szablony są w pliku [src/CalendarTemplates.cs](src/CalendarTemplates.cs). Dopisz metodę rysującą i dodaj ją do listy `CalendarTemplates.All`, a pojawi się w oknie aplikacji.

## Licencja

[MIT](LICENSE)
