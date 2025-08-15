namespace PruebaAsignacionFlujos.Models
{
    public class Step
    {
        public string Code { get; set; }
        public string Name { get; set; }
        public List<Field> InputFields { get; set; }
        public List<string> OutputFields { get; set; }
    }
}
