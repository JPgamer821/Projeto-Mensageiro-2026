
using System.Collections.Generic;

namespace Projeto_Mensageiro___LP2.Classes
{
    internal interface IRepositorioDeMensagens
    {
        void Guardar(Mensagem mensagem);
        List<Mensagem> Listar();
        bool Excluir(string id);
    }
}
