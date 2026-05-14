using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace ChatClient
{
    public class ChatClient
    {
        public void Start()
        {
            // Creo connessione TCP verso il server prendendo i dati dalla clase Config e lo stream per comunicare
            TcpClient client = new TcpClient(Config.HOST, Config.PORT);
            NetworkStream stream = client.GetStream();

            // Chiedo l'username e lo invio al server
            Console.Write("Username: ");
            string username = Console.ReadLine();

            Send(stream, username);

            Console.WriteLine("Connesso! Scrivi messaggi:\n");

            // Avvio un task per ricevere messaggi dal server
            Task.Run(() => Receive(stream));

            // Contatori messaggi con errori
            int contNull = 1;
            int contSingleLetter = 1;
            int contChar = 1;

            // Loop per inviare messaggi al server del gioco
            while (true)
            {
                string message = Console.ReadLine();

                if (message.Length == 0)
                {
                    if (contNull >= 0) // Errore messaggio vuoto + contatore
                    {
                        Console.WriteLine($"Scrivi una lettera! x{contNull}");
                        contNull++;
                    }
                }
                else if (message.Length > 1) // Errore più di una lettera + contatore
                {
                    Console.WriteLine($"Inserisci una sola lettera! x{contSingleLetter}");
                    contSingleLetter++;
                }
                else
                {
                    char carattere = message[0];

                    if (char.IsLetter(carattere)) // Controlla se è una lettera (A-Z o a-z)
                    {
                        try
                        {
                            Send(stream, message);
                        }
                        catch (IOException) // Se la connessione è chiusa, esce dal ciclo, altrimenti va in crash perchè il client cerca di inviare un messaggio al server già chiuso
                        {
                            Console.WriteLine("Partita terminata. Connessione chiusa.");
                            break; // Esce dal ciclo se la connessione si è chiusa
                        }
                    }
                    else
                    {
                        Console.WriteLine($"Il carattere inserito non è supportato per questo gioco x{contChar}");
                        contChar++;
                    }
                }
            }
        }

        private void Receive(NetworkStream stream)
        {
            byte[] buffer = new byte[Config.BUFFER_SIZE];

            try
            {
                int bytesRead;

                while ((bytesRead = stream.Read(buffer, 0, buffer.Length)) > 0) // Legge i messaggi finchè lo stream è aperto
                {
                    // Converte il messaggio ricevuto in byte a stringa, stampandolo
                    string messageFromServer = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                    Console.WriteLine(messageFromServer);
                }
            }
            catch
            {
                Console.WriteLine("Connessione chiusa.");
            }
        }

        private void Send(NetworkStream stream, string message)
        {
            // Converte la stringa in array di byte di tipo UTF8 e lo invia al server
            byte[] data = Encoding.UTF8.GetBytes(message);
            stream.Write(data, 0, data.Length);
        }
    }
}


