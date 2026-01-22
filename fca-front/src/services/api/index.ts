import axios from 'axios';
import type { AxiosInstance } from 'axios';

// Configuração base do Axios
export const apiClient: AxiosInstance = axios.create({
  baseURL: 'http://localhost:5000',
  timeout: 30000,
  withCredentials: true,
  headers: {
    'Content-Type': 'application/json',
  },
});

// Interceptor de request (adicionar token de autenticação)
apiClient.interceptors.request.use(
  (config) => {
    const token = localStorage.getItem('auth_token');
    if (token) {
      config.headers.Authorization = `Bearer ${token}`;
    }
    return config;
  },
  (error) => {
    return Promise.reject(error);
  }
);

// Interceptor de response (ex: tratamento de erros globais)
apiClient.interceptors.response.use(
  (response) => response,
  (error) => {
    if (error.response?.status === 401) {
      // Redirecionar para login ou refresh token
      console.error('Não autorizado');
    }
    return Promise.reject(error);
  }
);

// Re-exportar o client gerado pelo NSwag (após executar npm run generate-api)
// export * from './generated';
