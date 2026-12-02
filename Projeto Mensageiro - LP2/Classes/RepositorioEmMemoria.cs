
using System;
using System.Collections.Generic;
using Projeto_Mensageiro___LP2.Classes;

internal class RepositorioEmMemoria : IRepositorioDeMensagens
{
    private readonly List<Mensagem> mensagens = new List<Mensagem>();

    public void Guardar(Mensagem mensagem)
    {
        if (mensagem == null)
            throw new ArgumentNullException(nameof(mensagem));

        mensagens.Add(mensagem);
    }

    public List<Mensagem> Listar()
    {
        return new List<Mensagem>(mensagens);
    }

    public bool Excluir(string id)
    {
        Mensagem mensagem = mensagens.Find(m => m.Id == id);

        if (mensagem == null)
            return false;

        mensagens.Remove(mensagem);
        return true;
    }
}
