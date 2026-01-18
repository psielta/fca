import { Card } from 'primereact/card';
import { useAuth } from '../hooks/useAuth';

export function Dashboard() {
  const { user } = useAuth();

  return (
    <div className="grid">
      <div className="col-12">
        <h1 className="text-3xl font-bold text-900 mb-4">
          Bem-vindo, {user?.fullName || 'Usuario'}!
        </h1>
      </div>

      <div className="col-12 md:col-6 lg:col-3">
        <Card className="shadow-1">
          <div className="flex align-items-center gap-3">
            <div
              className="flex align-items-center justify-content-center border-circle"
              style={{
                width: '48px',
                height: '48px',
                backgroundColor: '#dbeafe',
              }}
            >
              <i className="pi pi-users text-blue-500 text-xl" />
            </div>
            <div>
              <span className="block text-500 font-medium mb-1">Usuarios</span>
              <span className="block text-900 font-bold text-2xl">24</span>
            </div>
          </div>
        </Card>
      </div>

      <div className="col-12 md:col-6 lg:col-3">
        <Card className="shadow-1">
          <div className="flex align-items-center gap-3">
            <div
              className="flex align-items-center justify-content-center border-circle"
              style={{
                width: '48px',
                height: '48px',
                backgroundColor: '#dcfce7',
              }}
            >
              <i className="pi pi-id-card text-green-500 text-xl" />
            </div>
            <div>
              <span className="block text-500 font-medium mb-1">Clientes</span>
              <span className="block text-900 font-bold text-2xl">152</span>
            </div>
          </div>
        </Card>
      </div>

      <div className="col-12 md:col-6 lg:col-3">
        <Card className="shadow-1">
          <div className="flex align-items-center gap-3">
            <div
              className="flex align-items-center justify-content-center border-circle"
              style={{
                width: '48px',
                height: '48px',
                backgroundColor: '#fef3c7',
              }}
            >
              <i className="pi pi-shopping-cart text-yellow-500 text-xl" />
            </div>
            <div>
              <span className="block text-500 font-medium mb-1">Pedidos</span>
              <span className="block text-900 font-bold text-2xl">89</span>
            </div>
          </div>
        </Card>
      </div>

      <div className="col-12 md:col-6 lg:col-3">
        <Card className="shadow-1">
          <div className="flex align-items-center gap-3">
            <div
              className="flex align-items-center justify-content-center border-circle"
              style={{
                width: '48px',
                height: '48px',
                backgroundColor: '#fee2e2',
              }}
            >
              <i className="pi pi-chart-line text-red-500 text-xl" />
            </div>
            <div>
              <span className="block text-500 font-medium mb-1">Receita</span>
              <span className="block text-900 font-bold text-2xl">R$ 45k</span>
            </div>
          </div>
        </Card>
      </div>

      <div className="col-12 lg:col-8">
        <Card title="Atividade Recente" className="shadow-1">
          <p className="text-600 m-0">
            Nenhuma atividade recente para exibir.
          </p>
        </Card>
      </div>

      <div className="col-12 lg:col-4">
        <Card title="Avisos" className="shadow-1">
          <ul className="list-none p-0 m-0">
            <li className="flex align-items-center gap-2 py-2 border-bottom-1 surface-border">
              <i className="pi pi-info-circle text-blue-500" />
              <span className="text-600">Sistema atualizado com sucesso</span>
            </li>
            <li className="flex align-items-center gap-2 py-2 border-bottom-1 surface-border">
              <i className="pi pi-exclamation-triangle text-yellow-500" />
              <span className="text-600">3 pedidos pendentes de aprovacao</span>
            </li>
            <li className="flex align-items-center gap-2 py-2">
              <i className="pi pi-check-circle text-green-500" />
              <span className="text-600">Backup realizado com sucesso</span>
            </li>
          </ul>
        </Card>
      </div>
    </div>
  );
}

export default Dashboard;
