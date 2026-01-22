using System;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;

class SimpleHttpServer
{
    static void Main()
    {
        Socket listenSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);

        IPEndPoint endPoint = new IPEndPoint(IPAddress.Any, 8000);
        listenSocket.Bind(endPoint);

        listenSocket.Listen(10);
        Console.WriteLine("Server started : http://localhost:8000....");

        while (true)
        {
            Socket clientSocket = listenSocket.Accept();
            Console.WriteLine("!Client Connected");

            byte[] buffer = new byte[1024];
            int receivedBytes = clientSocket.Receive(buffer);
            string requestData = Encoding.UTF8.GetString(buffer, 0, receivedBytes);

            string[] requestLines = requestData.Split('\n');
            string requestLine = requestLines[0];

            string[] requestLineParts = requestLine.Split(' ');
            string httpMethod = requestLineParts[0].Trim();
            string Target = requestLineParts[1].Trim();
            string httpVersion = requestLineParts[2].Trim();

            Console.WriteLine("request line?: " + requestLine);

            Console.WriteLine($"METHOD: {httpMethod}, Target: {Target} Version: {httpVersion}");

            Console.WriteLine("Request accepted");
            Console.WriteLine(requestData);

            string relativeRoute = Target.TrimStart('/');
            string projectRoot = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", ".."));
            string absoluteRoute = Path.GetFullPath(Path.Combine(projectRoot, relativeRoute));

            Console.WriteLine($"DEBUG - projectRoot: {projectRoot}");
            Console.WriteLine($"DEBUG - relativeRoute: {relativeRoute}");
            Console.WriteLine($"DEBUG - absoluteRoute: {absoluteRoute}");
            Console.WriteLine($"DEBUG - StartsWith check: {absoluteRoute.StartsWith(projectRoot)}");

            if (!absoluteRoute.StartsWith(projectRoot))
            {
                Console.WriteLine("403 Forbidden");
                string response403 = "HTTP/1.1 403 Forbidden\r\n" +
                                    "Content-Type: text/html; charset=utf-8\r\n" +
                                    "Content-Length: 12\r\n" +
                                    "\r\n" +
                                    "403 Forbidden";
                byte[] responseBytes403 = Encoding.UTF8.GetBytes(response403);
                clientSocket.Send(responseBytes403);
                clientSocket.Shutdown(SocketShutdown.Both);
                clientSocket.Close();
                continue;
            }

            int index = requestData.IndexOf("\r\n\r\n");
            if (index != -1)
            {
                string headers = requestData.Substring(0, index);
                Console.WriteLine($"Header: {headers}");
                string body = requestData.Substring(index + 4);
                Console.WriteLine($"Body: {body}");
            }

            switch (httpMethod)
            {
                case "GET":
                    try
                    {
                        if (!File.Exists(absoluteRoute))
                        {
                            string response404 = "HTTP/1.1 404 Not Found\r\n" +
                                                "Content-Type: text/html; charset=utf-8\r\n" +
                                                "Content-Length: 13\r\n" +
                                                "\r\n" +
                                                "404 Not Found";
                            byte[] responseBytes404 = Encoding.UTF8.GetBytes(response404);
                            clientSocket.Send(responseBytes404);
                        }
                        else
                        {
                            string htmlContent = File.ReadAllText(absoluteRoute);
                            int contentLenght = Encoding.UTF8.GetByteCount(htmlContent);
                            string response = "HTTP/1.1 200 OK\r\n" +
                                              "Content-Type: text/html; charset=utf-8\r\n" +
                                              $"Content-Length: {contentLenght}\r\n" +
                                              "\r\n" +
                                              htmlContent;

                            byte[] responseBytes = Encoding.UTF8.GetBytes(response);
                            clientSocket.Send(responseBytes);
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error: {ex.Message}");
                        string response500 = "HTTP/1.1 500 Internal Server Error\r\n" +
                                            "Content-Type: text/html; charset=utf-8\r\n" +
                                            "Content-Length: 21\r\n" +
                                            "\r\n" +
                                            "500 Server Error";
                        byte[] responseBytes500 = Encoding.UTF8.GetBytes(response500);
                        clientSocket.Send(responseBytes500);
                    }
                    break;
            }

            clientSocket.Shutdown(SocketShutdown.Both);
            clientSocket.Close();
        }
    }
}


