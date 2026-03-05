<font size="6"><b>GoodReads</b></font>

## Requisiti Tecnici
Per eseguire correttamente l'intero ecosistema in locale, assicurarsi di usare come sistema operativo **macOS** (utile per esecuzione in modalità Desktop MacCatalyst) e di avere installato:

* **.NET SDK 9.0**
* **Go (Golang)** (versione 1.18+)
* **Python 3.x**
* **Visual Studio Code** con le seguenti estensioni installate:
    * **C# Dev Kit** e **.NET MAUI** (per lo sviluppo e il debug del client)
    * **Go** (per il supporto al backend API)
    * **Python** 
* **Xcode** (Ultima versione stabile, necessaria per la compilazione MacCatalyst)



## Guida all'Installazione e Avvio

L'applicazione richiede che tutti i servizi siano attivi contemporaneamente. Si consiglia di aprire **tre terminali separati**.

### Passo 1: Avvio di Go
**Da riga di comando -**
Posizionarsi nella cartella del progetto:

```bash
cd Backend
go run main.go
```

### Passo 2: Avvio di Python
**Da riga di comando -**
Posizionarsi nella cartella del progetto:

```bash
cd python
python3 main.py
```

### Passo 3: Avvio del Client (.NET MAUI)
**Da riga di comando -**
Posizionarsi nella cartella del progetto:

```bash
dotnet build -t:Run -f net9.0-maccatalyst
```

**Da VS Code -**
Dall cartella principale del progetto:
1. Cliccare sulle parentesi graffe `{}` nella barra in basso.
2. Selezionare **GoodReads** > **Debug** > **net9.0-maccatalyst** (o "My Mac").
3. Premere il pulsante **Run/Play**.



## API Esterne e Configurazione

### Google Books API
Il progetto si interfaccia con le API pubbliche di Google Books per recuperare i metadati dei libri (titoli, autori, copertine, descrizioni).

* **Stato Autenticazione:** **Non Richiesta** (Accesso Pubblico).
* **Configurazione:** L'applicazione sfrutta le quote gratuite per chiamate anonime. **Non è necessario inserire alcuna API Key** o file di configurazione segreto per eseguire il progetto; le chiamate funzioneranno immediatamente dopo l'avvio.


