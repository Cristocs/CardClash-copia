namespace TCG.Shared.Model;

public class Violation
{
    public string Code { get; set; } = "";
    public List<string> CardIds { get; set; } = [];
    public string Message { get; set; } = "";
    
    // message is a text including the violation like pikachu is 5 copies, max is 4
}