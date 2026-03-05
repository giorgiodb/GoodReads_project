package main

import (
	"bytes"
	"database/sql"
	"encoding/json"
	"fmt"
	"io"
	"log"
	"net/http"
	"strings"
	"time"

	"github.com/golang-jwt/jwt/v5"
	_ "github.com/mattn/go-sqlite3"
	"golang.org/x/crypto/bcrypt"
)

var jwtKey = []byte("")

var db *sql.DB

type UtenteRequest struct {
	Nome     string `json:"Nome"`
	Cognome  string `json:"Cognome"`
	Username string `json:"Username"`
	Email    string `json:"Email"`
	Password string `json:"Password"`
}

type LoginRequest struct {
	Username string `json:"Username"`
	Password string `json:"Password"`
}
type LoginResponse struct {
	Message     string `json:"Message"`
	Nome        string `json:"Username"`
	Token       string `json:"Token"`
	ReviewCount int    `json:"ReviewCount"`
	BookCount   int    `json:"BookCount"`
	PageCount   int    `json:"PageCount"`
}

type CheckRequest struct {
	Email string `json:"Email"`
}

type UpdatePasswordRequest struct {
	Email       string `json:"Email"`
	NewPassword string `json:"NewPassword"`
}

type Claims struct {
	Username string `json:"Username"`
	jwt.RegisteredClaims
}

type LibroRequest struct {
	Id           int    `json:"Id"`
	Username     string `json:"Username"`
	Titolo       string `json:"Titolo"`
	Autore       string `json:"Autore"`
	Immagine     string `json:"Immagine"`
	NumeroPagine int    `json:"NumeroPagine"`
	IsRead       bool   `json:"IsRead"`
}

type ReviewRequest struct {
	Id              int    `json:"Id"`
	Username        string `json:"Username"`
	TitoloLibro     string `json:"TitoloLibro"`
	AutoreLibro     string `json:"AutoreLibro"`
	Testo           string `json:"Testo"`
	VotoScrittura   int    `json:"VotoScrittura"`
	VotoTrama       int    `json:"VotoTrama"`
	VotoOriginalita int    `json:"VotoOriginalita"`
}

type MarkReadRequest struct {
	Id           int `json:"Id"`
	NumeroPagine int `json:"NumeroPagine"`
}

type PythonPayload struct {
	Titolo         string `json:"Titolo"`
	NumeroPagine   int    `json:"NumeroPagine"`
	IsRead         int    `json:"IsRead"`
	DataFine       string `json:"DataFine"`
	HasReview      bool   `json:"HasReview"`
	DataRecensione string `json:"DataRecensione"`
	Immagine       string `json:"Immagine"`
}

// ---INIZIALIZZAIZONE DB
func initDB() {
	var err error
	db, err = sql.Open("sqlite3", "./goodreads.db")
	if err != nil {
		log.Fatal(err)
	}

	// --- TABELLA UTENTI
	sqlStmtUser := `
	CREATE TABLE IF NOT EXISTS utenti (
		id INTEGER PRIMARY KEY AUTOINCREMENT,
		nome TEXT,
		cognome TEXT,
		username TEXT,
		email TEXT,
		password TEXT,
		review_count INTEGER DEFAULT 0,
		book_count INTEGER DEFAULT 0,
    	page_count INTEGER DEFAULT 0
	);
	`
	_, err = db.Exec(sqlStmtUser)
	if err != nil {
		log.Printf("%q: %s\n", err, sqlStmtUser)
		return
	}

	// --- TABELLA LIBRERIA
	sqlStmtBooks := `
    CREATE TABLE IF NOT EXISTS libreria (
        id INTEGER PRIMARY KEY AUTOINCREMENT,
        username TEXT,
        titolo TEXT,
        autore TEXT,
        immagine TEXT,
		numero_pagine INTEGER DEFAULT 0,
        is_read BOOLEAN DEFAULT 0,
		data_fine DATETIME
    );
    `
	_, err = db.Exec(sqlStmtBooks)
	if err != nil {
		log.Printf("Errore creazione tabella libreria: %q\n", err)
		return
	}

	// --- TABELLA RECENSIONI
	sqlStmtReviews := `
    CREATE TABLE IF NOT EXISTS recensioni (
        id INTEGER PRIMARY KEY AUTOINCREMENT,
        username TEXT,
        titolo_libro TEXT,
        autore_libro TEXT,
        testo TEXT,
        voto_scrittura INTEGER,
        voto_trama INTEGER,
        voto_originalita INTEGER,
		data_scrittura DATETIME DEFAULT CURRENT_DATE
    );
    `
	_, err = db.Exec(sqlStmtReviews)
	if err != nil {
		log.Printf("Errore creazione tabella recensioni: %q\n", err)
		return
	}
}

// --- REGISTRAZIONE UTENTE
func registerHandler(w http.ResponseWriter, r *http.Request) {
	if r.Method != http.MethodPost {
		http.Error(w, "Metodo non supportato", http.StatusMethodNotAllowed)
		return
	}

	var u UtenteRequest
	err := json.NewDecoder(r.Body).Decode(&u)
	if err != nil {
		http.Error(w, "Errore lettura dati", http.StatusBadRequest)
		return
	}

	fmt.Printf("Nuovo Utente: %s %s %s %s %s\n", u.Nome, u.Cognome, u.Username, u.Email, u.Password)

	hashedPassword, err := bcrypt.GenerateFromPassword([]byte(u.Password), bcrypt.DefaultCost)
	if err != nil {
		http.Error(w, "Errore nel processare la password", 500)
		return
	}
	passwordSicura := string(hashedPassword)

	stmt, err := db.Prepare("INSERT INTO utenti(nome, cognome, username, email, password) VALUES(?, ?, ?, ?, ?)")
	if err != nil {
		log.Fatal(err)
	}
	defer stmt.Close()

	_, err = stmt.Exec(u.Nome, u.Cognome, u.Username, u.Email, passwordSicura)
	if err != nil {
		log.Println(err)
		http.Error(w, "Errore salvataggio DB", 500)
		return
	}

	fmt.Println("Salvataggio utente riuscito!")
	w.WriteHeader(http.StatusOK)
	w.Write([]byte("Utente creato con successo"))
}

// --- CONTROLLO LOGIN
func loginHandler(w http.ResponseWriter, r *http.Request) {
	if r.Method != http.MethodPost {
		http.Error(w, "Metodo non consentito", http.StatusMethodNotAllowed)
		return
	}

	var creds LoginRequest
	err := json.NewDecoder(r.Body).Decode(&creds)
	if err != nil {
		http.Error(w, "Dati non validi", http.StatusBadRequest)
		return
	}

	var dbUsername, storedHash string
	var reviewCount, bookCount, pageCount int
	query := "SELECT username, password, review_count, book_count, page_count FROM utenti WHERE username = ?"
	err = db.QueryRow(query, creds.Username).Scan(&dbUsername, &storedHash, &reviewCount, &bookCount, &pageCount)

	if err != nil {
		if err == sql.ErrNoRows {
			http.Error(w, "Non autorizzato", http.StatusUnauthorized)
			return
		}
		log.Println("Errore query login:", err)
		http.Error(w, "Errore del server", http.StatusInternalServerError)
		return
	}

	err = bcrypt.CompareHashAndPassword([]byte(storedHash), []byte(creds.Password))
	if err != nil {
		log.Println("Login fallito per:", creds.Username)
		http.Error(w, "Non autorizzato", http.StatusUnauthorized)
		return
	}

	//creazione token
	expirationTime := time.Now().Add(24 * time.Hour)
	claims := &Claims{
		Username: dbUsername,
		RegisteredClaims: jwt.RegisteredClaims{
			ExpiresAt: jwt.NewNumericDate(expirationTime),
		},
	}
	token := jwt.NewWithClaims(jwt.SigningMethodHS256, claims)
	tokenString, err := token.SignedString(jwtKey)
	if err != nil {
		w.WriteHeader(http.StatusInternalServerError)
		return
	}

	w.WriteHeader(http.StatusOK)
	response := LoginResponse{
		Message:     "Login effettuato con successo",
		Nome:        dbUsername,
		Token:       tokenString,
		ReviewCount: reviewCount,
		BookCount:   bookCount,
		PageCount:   pageCount,
	}

	w.Header().Set("Content-Type", "application/json")
	json.NewEncoder(w).Encode(response)
}

// --- RECUPERO IL NOME DAL TOKEN
func getUserFromToken(r *http.Request) (string, error) {
	authHeader := r.Header.Get("Authorization")
	if authHeader == "" {
		return "", fmt.Errorf("token mancante")
	}

	tokenString := strings.TrimPrefix(authHeader, "Bearer ")

	claims := &Claims{}
	token, err := jwt.ParseWithClaims(tokenString, claims, func(token *jwt.Token) (interface{}, error) {
		return jwtKey, nil
	})

	if err != nil || !token.Valid {
		return "", fmt.Errorf("token non valido")
	}

	return claims.Username, nil
}

// --- CHECK EMAIL
func checkEmailHandler(w http.ResponseWriter, r *http.Request) {
	if r.Method != http.MethodPost {
		http.Error(w, "Metodo non supportato", http.StatusMethodNotAllowed)
		return
	}

	var req CheckRequest
	err := json.NewDecoder(r.Body).Decode(&req)
	if err != nil {
		http.Error(w, "JSON non valido", http.StatusBadRequest)
		return
	}

	var count int
	err = db.QueryRow("SELECT COUNT(*) FROM utenti WHERE email = ?", req.Email).Scan(&count)
	if err != nil {
		http.Error(w, "Errore Database", 500)
		return
	}

	if count > 0 {
		w.WriteHeader(http.StatusOK)
		w.Write([]byte("L'email esiste già nel db"))
	} else {
		w.WriteHeader(http.StatusNotFound)
		w.Write([]byte("Email non trovata"))
	}
}

// --- MODIFICA PASSWORD
func updatePasswordHandler(w http.ResponseWriter, r *http.Request) {
	if r.Method != http.MethodPost {
		http.Error(w, "Metodo non supportato", http.StatusMethodNotAllowed)
		return
	}

	var req UpdatePasswordRequest
	err := json.NewDecoder(r.Body).Decode(&req)
	if err != nil {
		http.Error(w, "Dati JSON non validi", http.StatusBadRequest)
		return
	}

	if req.Email == "" || req.NewPassword == "" {
		http.Error(w, "Email o Password mancanti", http.StatusBadRequest)
		return
	}

	hashedPassword, err := bcrypt.GenerateFromPassword([]byte(req.NewPassword), bcrypt.DefaultCost)
	if err != nil {
		http.Error(w, "Errore durante l'hashing della password", 500)
		return
	}

	stmt, err := db.Prepare("UPDATE utenti SET password=? WHERE email=?")
	if err != nil {
		fmt.Println("Errore Prepare:", err)
		http.Error(w, "Errore Database (Prepare)", 500)
		return
	}
	defer stmt.Close()

	res, err := stmt.Exec(string(hashedPassword), req.Email)
	if err != nil {
		fmt.Println("Errore Exec:", err)
		http.Error(w, "Errore durante l'aggiornamento", 500)
		return
	}

	rowsAffected, _ := res.RowsAffected()
	if rowsAffected == 0 {
		http.Error(w, "Email non trovata nel sistema", http.StatusNotFound)
		return
	}

	fmt.Printf("SUCCESSO: Password aggiornata per %s\n", req.Email)
	w.WriteHeader(http.StatusOK)
	w.Write([]byte("Password aggiornata con successo"))
}

// --- AGGIUNGI LIBRO ALLA LIBRERIA
func addBookHandler(w http.ResponseWriter, r *http.Request) {
	if r.Method != http.MethodPost {
		http.Error(w, "Metodo non supportato", http.StatusMethodNotAllowed)
		return
	}

	usernameFromToken, err := getUserFromToken(r)
	if err != nil {
		fmt.Println("ERRORE AUTH:", err)
		http.Error(w, "Non autorizzato: "+err.Error(), http.StatusUnauthorized)
		return
	}
	fmt.Println("Utente autenticato:", usernameFromToken)

	var l LibroRequest
	err = json.NewDecoder(r.Body).Decode(&l)
	if err != nil {
		http.Error(w, "Dati JSON non validi", http.StatusBadRequest)
		return
	}

	l.Username = usernameFromToken
	stmt, err := db.Prepare("INSERT INTO libreria(username, titolo, autore, immagine, numero_pagine, is_read) VALUES(?, ?, ?, ?, ?, 0)")
	if err != nil {
		log.Println(err)
		http.Error(w, "Errore Database", 500)
		return
	}
	defer stmt.Close()

	_, err = stmt.Exec(l.Username, l.Titolo, l.Autore, l.Immagine, l.NumeroPagine)
	if err != nil {
		log.Println(err)
		http.Error(w, "Errore salvataggio libro", 500)
		return
	}

	fmt.Printf("SUCCESSO: Libro aggiunto per %s: %s\n", l.Username, l.Titolo)
	w.WriteHeader(http.StatusOK)
	w.Write([]byte("Libro aggiunto con successo"))
}

// --- LEGGI I LIBRI DI UN UTENTE
func getBooksHandler(w http.ResponseWriter, r *http.Request) {
	if r.Method != http.MethodGet {
		http.Error(w, "Metodo non supportato", http.StatusMethodNotAllowed)
		return
	}

	usernameFromToken, err := getUserFromToken(r)
	if err != nil {
		http.Error(w, "Non autorizzato", http.StatusUnauthorized)
		return
	}

	rows, err := db.Query("SELECT id, username, titolo, autore, immagine, numero_pagine, is_read FROM libreria WHERE username = ?", usernameFromToken)
	if err != nil {
		http.Error(w, "Errore lettura DB", 500)
		return
	}
	defer rows.Close()

	var libri []LibroRequest
	for rows.Next() {
		var l LibroRequest
		if err := rows.Scan(&l.Id, &l.Username, &l.Titolo, &l.Autore, &l.Immagine, &l.NumeroPagine, &l.IsRead); err != nil {
			log.Println(err)
			continue
		}
		libri = append(libri, l)
	}

	w.Header().Set("Content-Type", "application/json")
	json.NewEncoder(w).Encode(libri)
}

// --- CANCELLA LIBRO CON QUEL ID
func deleteBookHandler(w http.ResponseWriter, r *http.Request) {
	if r.Method != http.MethodDelete {
		http.Error(w, "Metodo non supportato", http.StatusMethodNotAllowed)
		return
	}

	usernameFromToken, err := getUserFromToken(r)
	if err != nil {
		http.Error(w, "Non autorizzato", http.StatusUnauthorized)
		return
	}

	id := r.URL.Query().Get("id")
	if id == "" {
		http.Error(w, "ID mancante", http.StatusBadRequest)
		return
	}

	stmt, err := db.Prepare("DELETE FROM libreria WHERE id = ? AND username = ?")
	if err != nil {
		http.Error(w, "Errore DB", 500)
		return
	}
	defer stmt.Close()

	_, err = stmt.Exec(id, usernameFromToken)
	if err != nil {
		http.Error(w, "Errore durante cancellazione", 500)
		return
	}

	fmt.Printf("SUCCESSO: Libro %s cancellato per %s\n", id, usernameFromToken)
	w.WriteHeader(http.StatusOK)
	w.Write([]byte("Cancellato"))
}

// --- SEGNA LIBRO COME LETTO
func markAsReadHandler(w http.ResponseWriter, r *http.Request) {
	if r.Method != http.MethodPut {
		http.Error(w, "Metodo non supportato", http.StatusMethodNotAllowed)
		return
	}

	usernameFromToken, err := getUserFromToken(r)
	if err != nil {
		http.Error(w, "Non autorizzato", http.StatusUnauthorized)
		return
	}

	var req MarkReadRequest
	err = json.NewDecoder(r.Body).Decode(&req)
	if err != nil {
		http.Error(w, "Dati JSON non validi", http.StatusBadRequest)
		return
	}

	tx, err := db.Begin()
	if err != nil {
		http.Error(w, "Errore server", 500)
		return
	}

	res, err := tx.Exec("UPDATE libreria SET is_read = 1, data_fine = CURRENT_TIMESTAMP WHERE id = ? AND username = ?", req.Id, usernameFromToken)
	if err != nil {
		tx.Rollback()
		http.Error(w, "Errore aggiornamento libro", 500)
		return
	}

	rows, _ := res.RowsAffected()
	if rows == 0 {
		tx.Rollback()
		http.Error(w, "Libro non trovato", 404)
		return
	}

	_, err = tx.Exec("UPDATE utenti SET book_count = book_count + 1, page_count = page_count + ? WHERE username = ?", req.NumeroPagine, usernameFromToken)
	if err != nil {
		tx.Rollback()
		http.Error(w, "Errore aggiornamento statistiche utente", 500)
		return
	}
	tx.Commit()

	w.WriteHeader(http.StatusOK)
	w.Write([]byte("Libro completato e statistiche aggiornate"))
}

// --- AGGIUNGI RECENSIONI
func addReviewHandler(w http.ResponseWriter, r *http.Request) {
	if r.Method != http.MethodPost {
		http.Error(w, "Metodo non supportato", http.StatusMethodNotAllowed)
		return
	}

	usernameFromToken, err := getUserFromToken(r)
	if err != nil {
		http.Error(w, "Non autorizzato", http.StatusUnauthorized)
		return
	}

	var rev ReviewRequest
	err = json.NewDecoder(r.Body).Decode(&rev)
	if err != nil {
		http.Error(w, "Dati JSON non validi", http.StatusBadRequest)
		return
	}

	tx, err := db.Begin()
	if err != nil {
		http.Error(w, "Errore server", 500)
		return
	}

	stmt, err := tx.Prepare("INSERT INTO recensioni(username, titolo_libro, autore_libro, testo, voto_scrittura, voto_trama, voto_originalita) VALUES(?, ?, ?, ?, ?, ?, ?)")
	if err != nil {
		tx.Rollback()
		http.Error(w, "Errore prep query", 500)
		return
	}
	defer stmt.Close()

	_, err = stmt.Exec(usernameFromToken, rev.TitoloLibro, rev.AutoreLibro, rev.Testo, rev.VotoScrittura, rev.VotoTrama, rev.VotoOriginalita)
	if err != nil {
		tx.Rollback()
		http.Error(w, "Errore salvataggio recensione", 500)
		return
	}

	_, err = tx.Exec("UPDATE utenti SET review_count = review_count + 1 WHERE username = ?", usernameFromToken)
	if err != nil {
		tx.Rollback()
		http.Error(w, "Errore aggiornamento count", 500)
		return
	}

	err = tx.Commit()
	if err != nil {
		http.Error(w, "Errore commit transazione", 500)
		return
	}

	fmt.Printf("SUCCESSO: recensione aggiunta")
	w.WriteHeader(http.StatusOK)
	w.Write([]byte("Recensione aggiunta"))
}

// --- MODIFICA RECENSIONE
func updateReviewHandler(w http.ResponseWriter, r *http.Request) {
	if r.Method != http.MethodPut && r.Method != http.MethodPost {
		http.Error(w, "Metodo non supportato", http.StatusMethodNotAllowed)
		return
	}

	usernameFromToken, err := getUserFromToken(r)
	if err != nil {
		http.Error(w, "Non autorizzato", http.StatusUnauthorized)
		return
	}

	var rev ReviewRequest
	err = json.NewDecoder(r.Body).Decode(&rev)
	if err != nil {
		http.Error(w, "Dati JSON non validi", http.StatusBadRequest)
		return
	}

	if rev.Id == 0 {
		http.Error(w, "ID recensione mancante", http.StatusBadRequest)
		return
	}

	stmt, err := db.Prepare("UPDATE recensioni SET titolo_libro=?, autore_libro=?, testo=?, voto_scrittura=?, voto_trama=?, voto_originalita=? WHERE id=? AND username=?")
	if err != nil {
		http.Error(w, "Errore DB", 500)
		return
	}
	defer stmt.Close()

	res, err := stmt.Exec(rev.TitoloLibro, rev.AutoreLibro, rev.Testo, rev.VotoScrittura, rev.VotoTrama, rev.VotoOriginalita, rev.Id, usernameFromToken)
	if err != nil {
		http.Error(w, "Errore modifica", 500)
		return
	}

	rowsAffected, _ := res.RowsAffected()
	if rowsAffected == 0 {
		http.Error(w, "Recensione non trovata o non autorizzato", http.StatusNotFound)
		return
	}

	fmt.Printf("SUCCESSO: modifica eseguita")
	w.WriteHeader(http.StatusOK)
	w.Write([]byte("Recensione modificata"))
}

// --- CANCELLA RECENSIONE
func deleteReviewHandler(w http.ResponseWriter, r *http.Request) {
	if r.Method != http.MethodDelete {
		http.Error(w, "Metodo non supportato", http.StatusMethodNotAllowed)
		return
	}

	usernameFromToken, err := getUserFromToken(r)
	if err != nil {
		http.Error(w, "Non autorizzato", http.StatusUnauthorized)
		return
	}

	id := r.URL.Query().Get("id")
	if id == "" {
		http.Error(w, "ID mancante", http.StatusBadRequest)
		return
	}

	tx, err := db.Begin()
	if err != nil {
		http.Error(w, "Errore server", 500)
		return
	}

	res, err := tx.Exec("DELETE FROM recensioni WHERE id = ? AND username = ?", id, usernameFromToken)
	if err != nil {
		tx.Rollback()
		http.Error(w, "Errore cancellazione", 500)
		return
	}

	rowsAffected, _ := res.RowsAffected()
	if rowsAffected == 0 {
		tx.Rollback()
		http.Error(w, "Recensione non trovata", http.StatusNotFound)
		return
	}

	_, err = tx.Exec("UPDATE utenti SET review_count = review_count - 1 WHERE username = ?", usernameFromToken)
	if err != nil {
		tx.Rollback()
		http.Error(w, "Errore decremento count", 500)
		return
	}
	tx.Commit()

	fmt.Printf("SUCCESSO: cancellazione eseguita")
	w.WriteHeader(http.StatusOK)
	w.Write([]byte("Cancellata"))
}

// --- LEGGE RECENSIONI
func getReviewsHandler(w http.ResponseWriter, r *http.Request) {
	if r.Method != http.MethodGet {
		http.Error(w, "Metodo non supportato", http.StatusMethodNotAllowed)
		return
	}

	baseQuery := `SELECT id, username, titolo_libro, autore_libro, testo, voto_scrittura, voto_trama, voto_originalita FROM recensioni ORDER BY id DESC`
	rows, err := db.Query(baseQuery)
	if err != nil {
		log.Println("Errore query getReviews:", err)
		http.Error(w, "Errore lettura DB", 500)
		return
	}
	defer rows.Close()

	var reviews []ReviewRequest
	for rows.Next() {
		var rev ReviewRequest
		if err := rows.Scan(&rev.Id, &rev.Username, &rev.TitoloLibro, &rev.AutoreLibro, &rev.Testo, &rev.VotoScrittura, &rev.VotoTrama, &rev.VotoOriginalita); err != nil {
			log.Println("Scan error:", err)
			continue
		}
		reviews = append(reviews, rev)
	}

	w.Header().Set("Content-Type", "application/json")
	json.NewEncoder(w).Encode(reviews)
}

// --- RECUPERA STATISTICHE UTENTE
func getUserStatsHandler(w http.ResponseWriter, r *http.Request) {
	if r.Method != http.MethodGet {
		http.Error(w, "Metodo non supportato", http.StatusMethodNotAllowed)
		return
	}

	usernameFromToken, err := getUserFromToken(r)
	if err != nil {
		http.Error(w, "Non autorizzato", http.StatusUnauthorized)
		return
	}

	queryLibri := `SELECT titolo, numero_pagine, is_read, data_fine, immagine FROM libreria WHERE username = ?`
	rows, err := db.Query(queryLibri, usernameFromToken)
	if err != nil {
		log.Println("Errore query libreria:", err)
		http.Error(w, "Errore DB", 500)
		return
	}
	defer rows.Close()

	var payload []PythonPayload
	for rows.Next() {
		var titolo string
		var numPagine int
		var isReadBool bool
		var dataFine sql.NullString
		var immagine sql.NullString

		if err := rows.Scan(&titolo, &numPagine, &isReadBool, &dataFine, &immagine); err != nil {
			log.Println("Errore scan libro:", err)
			continue
		}

		var dataScrittura sql.NullString
		errReview := db.QueryRow("SELECT data_scrittura FROM recensioni WHERE username = ? AND titolo_libro = ?", usernameFromToken, titolo).Scan(&dataScrittura)

		hasRev := false
		dateRevStr := ""
		if errReview == nil && dataScrittura.Valid {
			hasRev = true
			dateRevStr = dataScrittura.String
		}

		dateEndStr := ""
		if dataFine.Valid {
			dateEndStr = dataFine.String
		}

		imgStr := ""
		if immagine.Valid {
			imgStr = immagine.String
		}

		isReadInt := 0
		if isReadBool {
			isReadInt = 1
		}

		p := PythonPayload{
			Titolo:         titolo,
			NumeroPagine:   numPagine,
			IsRead:         isReadInt,
			DataFine:       dateEndStr,
			HasReview:      hasRev,
			DataRecensione: dateRevStr,
			Immagine:       imgStr,
		}

		payload = append(payload, p)
	}

	jsonData, _ := json.Marshal(payload)

	resp, err := http.Post("http://127.0.0.1:8001/calculate", "application/json", bytes.NewBuffer(jsonData))
	if err != nil {
		log.Println("Errore chiamata Python:", err)
		http.Error(w, "Errore servizio statistiche", 500)
		return
	}
	defer resp.Body.Close()

	w.Header().Set("Content-Type", "application/json")
	io.Copy(w, resp.Body)
}

// --- MAIN
func main() {
	initDB()
	http.HandleFunc("/api/register", registerHandler)
	http.HandleFunc("/api/login", loginHandler)
	http.HandleFunc("/api/check-email", checkEmailHandler)
	http.HandleFunc("/api/update-password", updatePasswordHandler)

	http.HandleFunc("/api/addbook", addBookHandler)
	http.HandleFunc("/api/mybooks", getBooksHandler)
	http.HandleFunc("/api/deletebook", deleteBookHandler)
	http.HandleFunc("/api/markasread", markAsReadHandler)

	http.HandleFunc("/api/addreview", addReviewHandler)
	http.HandleFunc("/api/updatereview", updateReviewHandler)
	http.HandleFunc("/api/deletereview", deleteReviewHandler)
	http.HandleFunc("/api/getreviews", getReviewsHandler)

	http.HandleFunc("/api/stats", getUserStatsHandler)

	fmt.Println("Server Backend attivo su porta 8080. Database pronto.")
	log.Fatal(http.ListenAndServe(":8080", nil))
}
