using System;
using System.Windows.Forms;
using Guna.UI2.WinForms;
using System.Linq;

namespace OnClickSystem.Desktop
{
    public partial class FormPrincipal : Form
    {
        private Form formAtivo = null;

        public FormPrincipal()
        {
            InitializeComponent();
        }

        private void FormPrincipal_Load(object sender, EventArgs e)
        {
            // ADICIONE ESTA LINHA AQUI:
            MessageBox.Show("O código de Load está a funcionar!", "Teste");

            // 1. MOSTRAR O NOME DO USUÁRIO
            AtualizarLabelUsuario();

            // 2. INICIAR COM O DASHBOARD ABERTO
            this.BeginInvoke((MethodInvoker)delegate {
                btnDashboard.PerformClick();
            });
        }

        private void AtualizarLabelUsuario()
        {
            if (SessaoAtual.UsuarioLogado != null)
            {
                string nomeExibicao = SessaoAtual.UsuarioLogado.Nome;

                if (!string.IsNullOrWhiteSpace(nomeExibicao))
                {
                    // Pega o primeiro nome com segurança
                    string primeiroNome = nomeExibicao.Trim().Split(' ')[0];
                    lblNomeUsuario.Text = $"Olá, {primeiroNome}";
                }
                else
                {
                    // Se o nome estiver vazio no banco, mostra o perfil (Admin/Usuario)
                    lblNomeUsuario.Text = $"Olá, {SessaoAtual.UsuarioLogado.Perfil}";
                }
            }
            else
            {
                lblNomeUsuario.Text = "Olá, Visitante";
            }
        }

        private void AbrirFormNoPainel(Form formFilho)
        {
            if (formAtivo != null) formAtivo.Close();

            formAtivo = formFilho;
            formFilho.TopLevel = false;
            formFilho.FormBorderStyle = FormBorderStyle.None;
            formFilho.Dock = DockStyle.Fill;

            pnlConteudo.Controls.Clear(); // Garante que o painel esteja limpo
            pnlConteudo.Controls.Add(formFilho);
            pnlConteudo.Tag = formFilho;
            formFilho.BringToFront();
            formFilho.Show();
        }

        private void DestacarBotaoMenu(Guna2Button botaoClicado)
        {
            // Adicionei todos os seus botões aqui para o efeito visual funcionar em todos
            Guna2Button[] todosOsBotoes = { btnDashboard, btnMenuRede, btnFinanceiro2, btnKits, btnUsuarios, btnLogs };

            foreach (var botao in todosOsBotoes)
            {
                if (botao == null) continue;

                if (botao == botaoClicado)
                {
                    botao.FillColor = System.Drawing.Color.FromArgb(30, 41, 59);
                    botao.CustomBorderThickness = new Padding(4, 0, 0, 0);
                    botao.CustomBorderColor = System.Drawing.Color.FromArgb(94, 148, 255);
                }
                else
                {
                    botao.FillColor = System.Drawing.Color.Transparent;
                    botao.CustomBorderThickness = new Padding(0, 0, 0, 0);
                }
            }
        }

        private void btnDashboard_Click(object sender, EventArgs e)
        {
            DestacarBotaoMenu(btnDashboard);
            AbrirFormNoPainel(new FormDashboard());
        }

        private void btnRede_Click(object sender, EventArgs e)
        {
            DestacarBotaoMenu(btnMenuRede);
            AbrirFormNoPainel(new FormRede());
        }

        private void btnFinanceiro2_Click(object sender, EventArgs e)
        {
            DestacarBotaoMenu(btnFinanceiro2);
            AbrirFormNoPainel(new FormAdminFinanceiro());
        }

        private void btnKits_Click(object sender, EventArgs e)
        {
            DestacarBotaoMenu(btnKits);
            AbrirFormNoPainel(new FormAdminKits());
        }

        private void btnUsuarios_Click(object sender, EventArgs e)
        {
            DestacarBotaoMenu(btnUsuarios);
            AbrirFormNoPainel(new FormAdminUsuarios());
        }

        private void btnLogs_Click(object sender, EventArgs e)
        {
            DestacarBotaoMenu(btnLogs);
            AbrirFormNoPainel(new FormAdminLogs());
        }

        private void btnSair_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show("Deseja sair?", "Sair", MessageBoxButtons.YesNo) == DialogResult.Yes)
            {
                SessaoAtual.UsuarioLogado = null;
                System.Windows.Forms.Application.Restart();
            }
        }
    }
}