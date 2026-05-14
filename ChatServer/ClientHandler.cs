using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace ChatServer
{
    public class ClientHandler
    {
        // Variabili Client, Server, Stream (per la comunicazione)
        private readonly TcpClient _client;
        private readonly ChatServer _server;
        private NetworkStream _stream;

        public ClientHandler(TcpClient client, ChatServer server)
        {
            _client = client;
            _server = server;
        }

        public void Handle()
        {
            // Ottengo lo stream per comunicare con il client
            _stream = _client.GetStream();
            byte[] buffer = new byte[1024];

            List<string> parole = new List<string>();

            // Lettura elenco parole dal file parole.txt con StreamReader
            using (StreamReader sr = new StreamReader("parole.txt"))
            {
                string line;

                while (sr.ReadLine() != null) // Leggo ogni linea del file finchè non arrivo alla fine (non ci sono più righe --> null)
                {
                    line = sr.ReadLine(); // Leggo ogni linea del file
                    parole.Add(line);
                }
            }

            Random rnd = new Random();
           
            // Scelgo una parola random dal file parole.txt
            string secretWord = parole[rnd.Next(0, parole.Count - 1)].ToUpper();
            int attemptsLeft = 6;
            List<char> lettersAttempts = new List<char>();

            try
            {
                // Leggo il nome del giocatore inviato dal client e mostro messaggi tramite console
                int bytesRead = _stream.Read(buffer, 0, buffer.Length);
                string playerName = Encoding.UTF8.GetString(buffer, 0, bytesRead).Trim();

                Send($"Ciao {playerName}! Benvenuto all'Impiccato.\n");
                Send($"Istruzioni: Scrivi una lettera e premi Invio.\n");
                Send($"La parola da indovinare ha {secretWord.Length} lettere.\n");

                // Loop del gioco che continua solo se il giocatore ha ancora dei tentativi rimasti
                while (attemptsLeft > 0)
                {
                    // Mostra la parola fino a questo punto
                    MostraStato(playerName, secretWord, lettersAttempts, attemptsLeft);

                    // Controlla se il giocatore ha indovinato la parola completa
                    if (HaVinto(secretWord, lettersAttempts))
                    {
                        SalvaDatiPartita(playerName, lettersAttempts, true, attemptsLeft, secretWord);
                        Send("\nBRAVOOO! HAI INDOVINATO LA PAROLA!");                        
                        break;
                    }

                    // Legge input dal client e poi verifica se le lettere sono già state inserite o le rimetto
                    bytesRead = _stream.Read(buffer, 0, buffer.Length);
                    if (bytesRead == 0)
                        break;

                    // Converte il messaggio ricevuto in byte a stringa, stampandolo senza spazi e maiuscolo
                    string input = Encoding.UTF8.GetString(buffer, 0, bytesRead).Trim().ToUpper();

                    char letter = input[0]; // Prendo solo la prima lettera del messaggio

                    // Controlla se la lettera è già stata inserita, se no la aggiungo oppure tolgo una vita se sbaglio
                    if (lettersAttempts.Contains(letter))
                    {
                        Send($"Hai già provato la lettera '{letter}'! ");
                    }
                    else
                    {
                        lettersAttempts.Add(letter);

                        if (!secretWord.Contains(letter))
                        {
                            attemptsLeft--;

                            Send($"Sbagliato! La lettera '{letter}' non c'è.");
                            Send($"Vite rimaste: {attemptsLeft}\n");
                        }
                        else if (lettersAttempts.Contains(letter))
                        {
                            Send($"Ottimo! La lettera '{letter}' è presente.");
                        }
                    }

                }
                // Aggiornamento stato finale
                MostraStato(playerName, secretWord, lettersAttempts, attemptsLeft);

                // Controllo se il giocatore ha perso (finiti i 6 tentativi)
                if (attemptsLeft == 0)
                {
                    SalvaDatiPartita(playerName, lettersAttempts, false, attemptsLeft, secretWord);
                    Send($"\nSCARSOOO! HAI PERSOOO! La parola era: {secretWord}");
                }

            }
            catch (Exception ex) // Se il client tenta di inviare un messaggio al server gia chiuso lancio un errore per non andare in crash nel Send() del Client.cs
            {
                Console.WriteLine($"Errore con un client: {ex.Message}");
            }
            finally // Chiudo le connessioni
            {
                _server.RemoveClient(this);
                _client.Close();
            }
        }

        private void MostraStato(string playerName, string secretWord, List<char> lettersAttempts, int attemptsLeft)
        {
            string vocali = "AEIOU";
            Console.Clear();
            Console.WriteLine($"Giocatore: {playerName}");

            Console.Write("Parola: ");
            foreach (char c in secretWord)
            {
                if (lettersAttempts.Contains(c))
                {
                    Console.Write($"{c} "); // Mostro la lettera se è stata indovinata nella 'parola' sconosciuta
                }
                else if (vocali.Contains(c))
                {
                    Console.Write("+ "); // +   --> vocale da indovinare
                }
                else
                {
                    Console.Write("- "); // -   --> consonante da indovinare
                }
            }
            Console.WriteLine();

            Console.Write("Lettere tentate: ");
            ScriviLettereProvate(lettersAttempts);
            Console.WriteLine($"\nVite rimaste: {attemptsLeft}");
        }

        // Controllo per vedere se tutte le lettere sono state indovinate
        private bool HaVinto(string secretWord, List<char> lettersAttempts)
        {
            foreach (char c in secretWord)
            {
                if (lettersAttempts.Contains(c) == false)
                {
                    return false;
                }
            }
            return true;
        }

        // Scrittura su file DatiPartite.txt dei dati
        private void SalvaDatiPartita(string username, List<char> lettersAttempts, bool vinto, int attemptsLeft, string secretWord)
        {
            using (StreamWriter sw = new StreamWriter("DatiPartite.txt", true))
            {
                sw.WriteLine($"Nome utente: {username}");
                sw.Write($"Elenco lettere usate: ");
                foreach (char c in lettersAttempts)
                {
                    sw.Write($"{c} ");
                }
                sw.WriteLine();
                sw.WriteLine($"Tentativi rimasti: {attemptsLeft}");
                if (vinto == true)
                {
                    sw.WriteLine("Esito partita: VITTORIA");
                }
                else
                {
                    sw.WriteLine("Esito partita: SCONFITTA");
                }
                sw.WriteLine($"La parola era: {secretWord}");
                sw.WriteLine("\n\n\n");
            }
        }

        private void ScriviLettereProvate(List<char> lettersAttempts)
        {
            foreach (char c in lettersAttempts)
            {
                Console.Write($"{c} ");
            }
        }

        public void Send(string message)
        {
            try
            {
                // Converte il messaggio in byte e lo invia al client
                byte[] data = Encoding.UTF8.GetBytes(message);
                _stream.Write(data, 0, data.Length);
            }
            catch
            {
                // Client probabilmente disconnesso
            }
        }
    }
}

