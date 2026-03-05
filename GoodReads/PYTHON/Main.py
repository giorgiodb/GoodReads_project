from fastapi import FastAPI, HTTPException
from pydantic import BaseModel
from typing import List, Optional
import pandas as pd
import traceback
from email.mime.text import MIMEText
from email.mime.multipart import MIMEMultipart
import smtplib
import requests
import random

app = FastAPI()

SMTP_SERVER = "smtp.gmail.com"
SMTP_PORT = 587
SENDER_EMAIL = ""
SENDER_PASSWORD = ""
GO_BASE_URL= "http://localhost:8080/api"

otp_store = {}

class EmailSchema(BaseModel):
    email: str

class VerifySchema(BaseModel):
    email: str
    otp: str

class ResetSchema(BaseModel):
    email: str
    otp: str
    new_password: str

class LibroInput(BaseModel):
    Titolo: Optional[str] = "Senza Titolo"
    NumeroPagine: Optional[int] = 0
    IsRead: Optional[int] = 0
    DataFine: Optional[str] = None       
    HasReview: Optional[bool] = False            
    DataRecensione: Optional[str] = None
    Immagine: Optional[str] = ""

def get_default_values():
    return {
        "UserLevel": { 
            "Nome": "Lettore Novizio", 
            "Prossimo": "Appassionato",
            "ProgressoPercentuale": 0.0, 
            "XpTotali": 0, 
            "XpMancanti": 1000 
        },
        "KpiGenerali": { 
            "LibriTotali": 0, 
            "PagineTotali": 0, 
            "RecensioniTotali": 0,
            "OreTotali": 0,
            "TassoRecensioni": "0%",
            "LibroRecord": "Nessuno",
            "PagineRecord": 0,
            "ImmagineLibroRecord": ""
        },
        "StoricoMensile": []
    }

@app.post("/calculate")
def calculate_stats(libri: Optional[List[LibroInput]] = None):
    response_data = get_default_values()
    try:
        if not libri:
            return response_data
        
        df = pd.DataFrame([l.model_dump() for l in libri])
        
        if df.empty:
            return response_data
        
        # --- SISTEMAZIONE DATE
        if 'DataFine' in df.columns:
            df['DataFine'] = df['DataFine'].astype(str).str.strip().str[:10]
            df['DataFine'] = pd.to_datetime(df['DataFine'], errors='coerce')

        if 'DataRecensione' in df.columns:
            df['DataRecensione'] = df['DataRecensione'].astype(str).str.strip().str[:10]
            df['DataRecensione'] = pd.to_datetime(df['DataRecensione'], errors='coerce')
        
         # --- VALORI GENERALI
        df_letti = df[df['IsRead'] == 1].copy()

        if df_letti.empty:
            return response_data
        
        tot_libri = len(df_letti)
        tot_pagine = int(df_letti['NumeroPagine'].sum()) if not df_letti.empty else 0
        tot_recensioni = int(df['HasReview'].sum())
        
        tasso_recensioni = "0%"
        if tot_libri > 0:
            perc = int((tot_recensioni / tot_libri) * 100)
            tasso_recensioni = f"{perc}%"

        ore_totali = int((tot_pagine * 5) / 60)

        libro_record = "Nessuno"
        pagine_record = 0
        immagine_record = ""
        if not df_letti.empty:
            idx_max = df_letti['NumeroPagine'].idxmax()
            libro_record = df_letti.loc[idx_max, 'Titolo']
            pagine_record = int(df_letti.loc[idx_max, 'NumeroPagine'])

            if 'Immagine' in df_letti.columns:
                val_img = df_letti.loc[idx_max, 'Immagine']
                if val_img and str(val_img) != 'nan' and str(val_img) != 'None':
                    immagine_record = str(val_img)
    
        # --- LEVEL
        livelli = [
            (0, "Lettore Novizio"), (1000, "Appassionato"), (5000, "Lettore Accanito"),
            (15000, "Bibliotecario"), (30000, "Maestro della Lettura"), (50000, "Icona Letteraria")
        ]
        
        livello_corrente = "Lettore Novizio"
        prossimo_livello = "Appassionato"
        soglia_prossimo = 1000
        soglia_precedente = 0
        
        for soglia, nome in livelli:
            if tot_pagine >= soglia:
                livello_corrente = nome
                soglia_precedente = soglia
            else:
                prossimo_livello = nome
                soglia_prossimo = soglia
                break
            
        progresso = 0.0
        xp_mancanti = int(soglia_prossimo - tot_pagine)
        if soglia_prossimo > soglia_precedente:
            progresso = (tot_pagine - soglia_precedente) / (soglia_prossimo - soglia_precedente)


        # --- MENSILI
        letture_mensili = pd.DataFrame()
        temp_letti = df_letti.dropna(subset=['DataFine']).copy()
        
        if not temp_letti.empty:
            temp_letti = temp_letti.set_index('DataFine')
            temp_letti.index = pd.DatetimeIndex(temp_letti.index)
            letture_mensili = temp_letti.resample('ME').agg({
                'Titolo': 'count',
                'NumeroPagine': 'sum'
            }).rename(columns={'Titolo': 'libri_letti', 'NumeroPagine': 'pagine_lette'}) 

        
        recensioni_mensili = pd.DataFrame()
        df_recensiti = df[df['HasReview'] == True].copy()
        temp_rec = df_recensiti.dropna(subset=['DataRecensione']).copy()
        
        if not temp_rec.empty:
            temp_rec = temp_rec.set_index('DataRecensione')
            temp_rec.index = pd.DatetimeIndex(temp_rec.index)
            recensioni_mensili = temp_rec.resample('ME').agg({
                'HasReview': 'count'
            }).rename(columns={'HasReview': 'recensioni_fatte'})

        timeline = pd.merge(letture_mensili, recensioni_mensili, left_index=True, right_index=True, how='outer').fillna(0)
        
        for col in ['libri_letti', 'pagine_lette', 'recensioni_fatte']:
            if col not in timeline.columns:
                timeline[col] = 0.0

        chart_data = []
        if not timeline.empty:
            timeline = timeline.sort_index()
            for data, row in timeline.iterrows():
                if pd.isna(data): 
                    continue
        
                chart_data.append({
                    "Periodo": data.strftime("%b"), 
                    "Anno": data.year,
                    "LibriLetti": int(row['libri_letti']),
                    "PagineLette": int(row['pagine_lette']),
                    "RecensioniFatte": int(row['recensioni_fatte']),
                })
        
        # --- Assegnazione 
        response_data["UserLevel"]["Nome"] = livello_corrente
        response_data["UserLevel"]["Prossimo"] = prossimo_livello
        response_data["UserLevel"]["XpTotali"] = tot_pagine
        response_data["UserLevel"]["XpMancanti"] = xp_mancanti
        response_data["UserLevel"]["ProgressoPercentuale"] = round(progresso, 2)

        response_data["KpiGenerali"]["LibriTotali"] = tot_libri
        response_data["KpiGenerali"]["PagineTotali"] = tot_pagine
        response_data["KpiGenerali"]["OreTotali"] = ore_totali
        response_data["KpiGenerali"]["RecensioniTotali"] = tot_recensioni
        response_data["KpiGenerali"]["TassoRecensioni"] = tasso_recensioni
        response_data["KpiGenerali"]["LibroRecord"] = libro_record
        response_data["KpiGenerali"]["PagineRecord"] = pagine_record
        response_data["KpiGenerali"]["ImmagineLibroRecord"] = immagine_record
        
        response_data["StoricoMensile"] = chart_data
        
        return response_data

    except Exception:
        print("--- ERRORE CALCOLO STATISTICHE ---")
        traceback.print_exc()
        return get_default_values()
    

# --- INVIO EMAIL RECUPERO
def send_otp_email(recipient_email, otp_code):
    try:
        msg = MIMEMultipart()
        msg['From'] = SENDER_EMAIL
        msg['To'] = recipient_email
        msg['Subject'] = "Codice di Recupero Password - GoodReads"

        html_body = f"""
        <html>
            <body style="font-family: Arial, sans-serif; text-align: center; color: #333;">
                <div style="padding: 20px; border: 1px solid #ddd; border-radius: 10px; max-width: 400px; margin: auto;">
                    <h2 style="color: #D9702F;">GoodReads</h2>
                    <p>Hai richiesto di reimpostare la tua password.</p>
                    <p>Ecco il tuo codice di verifica:</p>
                    <h1 style="background-color: #f4f4f4; padding: 10px; border-radius: 5px; letter-spacing: 5px;">{otp_code}</h1>
                    <p style="font-size: 12px; color: gray;">Se non sei stato tu, ignora questa email.</p>
                </div>
            </body>
        </html>
        """
        
        msg.attach(MIMEText(html_body, 'html'))
        server = smtplib.SMTP(SMTP_SERVER, SMTP_PORT)
        server.starttls()
        server.login(SENDER_EMAIL, SENDER_PASSWORD)
        server.sendmail(SENDER_EMAIL, recipient_email, msg.as_string())
        server.quit()
        
        print(f"[EMAIL] Inviata con successo a {recipient_email}")
        return True

    except Exception as e:
        print(f"[ERRORE EMAIL] {e}")
        return False

# --- STEP1: RICHIEDE OTP
@app.post("/forgot-password")
def forgot_password(data: EmailSchema):
    try:
        url = f"{GO_BASE_URL}/check-email"
        check_payload = {"Email": data.email}
        check_response = requests.post(url, json=check_payload)

        if check_response.status_code == 404:
            raise HTTPException(status_code=404, detail="Email non trovata")
        
        if check_response.status_code != 200:
             raise HTTPException(status_code=500, detail="Errore verifica email")

    except requests.exceptions.ConnectionError:
        raise HTTPException(status_code=500, detail="Impossibile connettersi al Database")

    otp_code = str(random.randint(1000, 9999))
    otp_store[data.email] = otp_code
    
    email_sent = send_otp_email(data.email, otp_code)
    
    if email_sent:
        return {"message": "OTP inviato via email"}
    else:
        raise HTTPException(status_code=500, detail="Impossibile inviare email")

# --- STEP2: VERIFICA OTP
@app.post("/verify-otp")
def verify_otp(data: VerifySchema):
    saved_otp = otp_store.get(data.email)
    
    if saved_otp and saved_otp == data.otp:
        return {"message": "Codice valido"}
    
    raise HTTPException(status_code=400, detail="Codice non valido o scaduto")

# --- STEP3: RESET PASSWORD
@app.post("/reset-password")
def reset_password(data: ResetSchema):
    if otp_store.get(data.email) != data.otp:
        raise HTTPException(status_code=400, detail="OTP non valido")

    print(f"[PYTHON] OTP Verificato. Contatto Go per aggiornare DB...")

    try:
        url = f"{GO_BASE_URL}/update-password"
        go_payload = {
            "Email": data.email,
            "NewPassword": data.new_password
        }
        response = requests.post(url, json=go_payload)

        if response.status_code == 200:
            del otp_store[data.email]
            return {"message": "Password aggiornata con successo"}
        else:
            print(f"[ERRORE GO] Status: {response.status_code}")
            raise HTTPException(status_code=500, detail="Errore durante il salvataggio su Go")

    except Exception as e:
        print(f"[ERRORE CONNESSIONE] {e}")
        raise HTTPException(status_code=500, detail="Servizio Go non raggiungibile")


if __name__ == "__main__":
    import uvicorn
    uvicorn.run(app, host="127.0.0.1", port=8001)