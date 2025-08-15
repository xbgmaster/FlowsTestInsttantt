using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using System.Threading.Tasks;

public class EmailService
{
    private readonly string smtpServer = "smtp.gmail.com"; // o el servidor que uses
    private readonly int smtpPort = 587;
    private readonly string smtpUser = "alejandropruebainsttantt@gmail.com";
    private readonly string smtpPass = "eona ajuk xzaf mtlt";

    public async Task<bool> SendEmailAsync(string toEmail, string subject, string body)
    {
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress("insttanttPrueba", smtpUser));
        message.To.Add(new MailboxAddress("", toEmail));
        message.Subject = subject;


        message.Body = new TextPart("html")
        {
            Text = $@"
            <html>
                <body style='font-family: Arial, sans-serif;'>
                    <h1 style='color: #2c3e50;'>Resultado del flujo - Prueba Insttantt</h1>
                    <p>El siguiente resultado es generado desde el API desarrollada por <strong>Alejandro Esteban Mora Echeverry</strong>.</p>
                    <h3>Contenido JSON:</h3>
                    <pre style='background-color: #f4f4f4; padding: 10px; border-radius: 5px; font-size: 14px;'>
                    {body}
                    </pre>
                 </body>
              </html>"
        };
        using var client = new SmtpClient();
        try
        {
            client.ServerCertificateValidationCallback = (s, c, h, e) => true;
            await client.ConnectAsync(smtpServer, smtpPort, SecureSocketOptions.StartTls);
            await client.AuthenticateAsync(smtpUser, smtpPass);
            await client.SendAsync(message);
            await client.DisconnectAsync(true);
            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error al enviar correo: {ex.Message}");
            return false;
        }
    }
}
