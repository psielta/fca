import { Card } from 'primereact/card';
import { useAuth } from '../hooks/useAuth';
import { PageLayout } from '../components/layout/PageLayout';

interface StatCardProps {
  icon: string;
  iconVariant: 'primary' | 'success' | 'warning' | 'danger';
  label: string;
  value: string | number;
}

function StatCard({ icon, iconVariant, label, value }: StatCardProps) {
  return (
    <Card className={`stat-card stat-${iconVariant} h-full`}>
      <div className="flex align-items-center gap-3">
        <div className={`stat-icon ${iconVariant}`}>
          <i className={icon} />
        </div>
        <div>
          <div className="stat-label">{label}</div>
          <div className="stat-value">{value}</div>
        </div>
      </div>
    </Card>
  );
}

export function Dashboard() {
  const { user } = useAuth();

  return (
    <PageLayout
      title={`Bem-vindo, ${user?.fullName || 'Usuario'}!`}
      subtitle="Aqui esta um resumo do seu sistema"
      breadcrumb={[{ label: 'Dashboard' }]}
    >
      <div className="grid">
        <div className="col-12 md:col-6 lg:col-3">
          <StatCard
            icon="pi pi-users"
            iconVariant="primary"
            label="Usuarios"
            value={24}
          />
        </div>

        <div className="col-12 md:col-6 lg:col-3">
          <StatCard
            icon="pi pi-id-card"
            iconVariant="success"
            label="Clientes"
            value={152}
          />
        </div>

        <div className="col-12 md:col-6 lg:col-3">
          <StatCard
            icon="pi pi-shopping-cart"
            iconVariant="warning"
            label="Pedidos"
            value={89}
          />
        </div>

        <div className="col-12 md:col-6 lg:col-3">
          <StatCard
            icon="pi pi-chart-line"
            iconVariant="danger"
            label="Receita"
            value="R$ 45k"
          />
        </div>

        <div className="col-12 lg:col-8">
          <Card className="h-full">
            <div className="flex align-items-center gap-2 mb-3">
              <i className="pi pi-clock text-500" />
              <span className="font-semibold text-900">Atividade Recente</span>
            </div>
            <div className="text-center py-5">
              <i className="pi pi-inbox text-4xl text-300 mb-3" style={{ display: 'block' }} />
              <p className="text-500 m-0">Nenhuma atividade recente para exibir.</p>
            </div>
          </Card>
        </div>

        <div className="col-12 lg:col-4">
          <Card className="h-full">
            <div className="flex align-items-center gap-2 mb-3">
              <i className="pi pi-bell text-500" />
              <span className="font-semibold text-900">Avisos</span>
            </div>
            <div className="flex flex-column gap-3">
              <div className="flex align-items-center gap-3 p-3 border-round" style={{ background: 'var(--surface-hover)' }}>
                <div className="flex align-items-center justify-content-center border-round" style={{ width: '32px', height: '32px', background: 'rgba(59, 130, 246, 0.1)' }}>
                  <i className="pi pi-info-circle text-blue-500" />
                </div>
                <span className="text-700 text-sm">Sistema atualizado com sucesso</span>
              </div>
              <div className="flex align-items-center gap-3 p-3 border-round" style={{ background: 'var(--surface-hover)' }}>
                <div className="flex align-items-center justify-content-center border-round" style={{ width: '32px', height: '32px', background: 'rgba(245, 158, 11, 0.1)' }}>
                  <i className="pi pi-exclamation-triangle text-yellow-500" />
                </div>
                <span className="text-700 text-sm">3 pedidos pendentes de aprovacao</span>
              </div>
              <div className="flex align-items-center gap-3 p-3 border-round" style={{ background: 'var(--surface-hover)' }}>
                <div className="flex align-items-center justify-content-center border-round" style={{ width: '32px', height: '32px', background: 'rgba(34, 197, 94, 0.1)' }}>
                  <i className="pi pi-check-circle text-green-500" />
                </div>
                <span className="text-700 text-sm">Backup realizado com sucesso</span>
              </div>
            </div>
          </Card>
        </div>
      </div>
    </PageLayout>
  );
}

export default Dashboard;
