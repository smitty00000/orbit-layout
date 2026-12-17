# Orbit Layout v1.5.1-beta.2

## Русский

Обновлятор теперь ждёт доступа к GitHub до 30 секунд на сетевой этап и повторяет соединение, если файрвол сразу его отклонил. Отдельный установщик показывает оставшееся время и кнопку «Отмена». Разрешить доступ в файрволе нужно самостоятельно; программа не меняет его правила. При отмене или истечении времени запускается прежняя версия.

Проверены повторное соединение после временного отказа, отмена, предел 30000 мс при постоянном отказе, реальные файлы GitHub и проверки целостности/отката. Ошибки сертификатов и контрольных сумм не обходятся.

В старых 1.5.0 установщик ещё не умеет ждать: если файрвол мешает обновлению, завершите программу и один раз распакуйте новый ZIP в прежнюю папку. Локальная 1.5.1-beta.1 уже содержит исправление и может обновиться на beta.2 кнопкой «Обновить».

## Română

Actualizatorul așteaptă accesul la GitHub până la 30 de secunde pentru fiecare etapă de rețea și reîncearcă dacă firewallul refuză imediat conexiunea. Programul separat de instalare afișează timpul rămas și butonul Anulare. Permisiunea se acordă manual în firewall; regulile sale nu sunt modificate. La anulare sau expirarea timpului este pornită versiunea anterioară.

Au trecut testele pentru refuz temporar urmat de succes, anulare, limita măsurată de 30000 ms, fișierele reale GitHub și verificarea integrității/revenirii. Erorile de certificat și ale sumelor de control nu sunt ocolite.

Dacă firewallul blochează actualizarea din 1.5.0, închideți programul și extrageți noul ZIP în același dosar o dată. Versiunea locală 1.5.1-beta.1 include deja corecția și poate instala beta.2 din aplicație.

## English

The updater now waits up to 30 seconds per network stage and retries when a firewall immediately denies a connection. The separate installer shows a countdown and Cancel button. Grant access in your firewall yourself; the app does not change firewall rules. Cancellation or timeout restarts the previous version.

Tests cover temporary denial followed by success, cancellation, a measured 30000 ms persistent-denial limit, real GitHub files, integrity checks and rollback. Certificate and checksum failures are not bypassed.

If your firewall prevents updating from 1.5.0, exit the app and extract the new ZIP to the same folder once. Locally installed 1.5.1-beta.1 already includes the fix and can update to beta.2 from the app.