import { useEffect } from 'react';
import { useForm, Controller } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import { useNavigate, Link } from 'react-router-dom';
import { InputText } from 'primereact/inputtext';
import { Password } from 'primereact/password';
import { Button } from 'primereact/button';
import { Message } from 'primereact/message';
import { Card } from 'primereact/card';
import { useAppDispatch, useAppSelector } from '../../store';
import { registerRequest, selectAuthStatus, selectAuthError, selectIsAuthenticated } from './authSlice';
import { registerSchema, type RegisterFormData } from './auth.schemas';

export function Register() {
  const dispatch = useAppDispatch();
  const navigate = useNavigate();
  const status = useAppSelector(selectAuthStatus);
  const error = useAppSelector(selectAuthError);
  const isAuthenticated = useAppSelector(selectIsAuthenticated);

  const {
    control,
    handleSubmit,
    formState: { errors },
  } = useForm<RegisterFormData>({
    resolver: zodResolver(registerSchema),
    defaultValues: {
      email: '',
      password: '',
      fullName: '',
      tenantName: '',
    },
  });

  useEffect(() => {
    if (isAuthenticated) {
      navigate('/');
    }
  }, [isAuthenticated, navigate]);

  const onSubmit = (data: RegisterFormData) => {
    dispatch(registerRequest(data));
  };

  const isLoading = status === 'loading';

  return (
    <div className="flex align-items-center justify-content-center min-h-screen surface-ground p-3">
      <div className="flex flex-column align-items-center w-full" style={{ maxWidth: '400px' }}>
        <div className="flex align-items-center gap-3 mb-4">
          <img src="/logo.svg" alt="FCA Logo" style={{ height: '48px', width: 'auto' }} />
          <span className="text-4xl font-bold text-primary">FCA</span>
        </div>
        <Card title="Criar Conta" className="w-full">
        <form onSubmit={handleSubmit(onSubmit)} className="flex flex-column gap-3">
          {error && <Message severity="error" text={error} className="w-full" />}

          <div className="flex flex-column gap-2">
            <label htmlFor="fullName">Nome completo</label>
            <Controller
              name="fullName"
              control={control}
              render={({ field }) => (
                <InputText
                  id="fullName"
                  {...field}
                  placeholder="Seu nome completo"
                  className={`w-full ${errors.fullName ? 'p-invalid' : ''}`}
                  disabled={isLoading}
                />
              )}
            />
            {errors.fullName && (
              <small className="p-error">{errors.fullName.message}</small>
            )}
          </div>

          <div className="flex flex-column gap-2">
            <label htmlFor="email">Email</label>
            <Controller
              name="email"
              control={control}
              render={({ field }) => (
                <InputText
                  id="email"
                  {...field}
                  placeholder="seu@email.com"
                  className={`w-full ${errors.email ? 'p-invalid' : ''}`}
                  disabled={isLoading}
                />
              )}
            />
            {errors.email && (
              <small className="p-error">{errors.email.message}</small>
            )}
          </div>

          <div className="flex flex-column gap-2">
            <label htmlFor="password">Senha</label>
            <Controller
              name="password"
              control={control}
              render={({ field }) => (
                <Password
                  id="password"
                  {...field}
                  placeholder="Sua senha"
                  toggleMask
                  className={`w-full ${errors.password ? 'p-invalid' : ''}`}
                  disabled={isLoading}
                  inputClassName="w-full"
                  pt={{ root: { className: 'w-full' } }}
                  promptLabel="Digite uma senha"
                  weakLabel="Fraca"
                  mediumLabel="Media"
                  strongLabel="Forte"
                />
              )}
            />
            {errors.password && (
              <small className="p-error">{errors.password.message}</small>
            )}
            <small className="text-500">
              Minimo 8 caracteres, com maiuscula, minuscula e numero
            </small>
          </div>

          <div className="flex flex-column gap-2">
            <label htmlFor="tenantName">Nome da Organizacao (opcional)</label>
            <Controller
              name="tenantName"
              control={control}
              render={({ field }) => (
                <InputText
                  id="tenantName"
                  {...field}
                  placeholder="Nome da sua empresa ou organizacao"
                  className={`w-full ${errors.tenantName ? 'p-invalid' : ''}`}
                  disabled={isLoading}
                />
              )}
            />
            {errors.tenantName && (
              <small className="p-error">{errors.tenantName.message}</small>
            )}
            <small className="text-500">
              Se nao informado, sera criado automaticamente
            </small>
          </div>

          <Button
            type="submit"
            label={isLoading ? 'Criando conta...' : 'Criar conta'}
            icon={isLoading ? 'pi pi-spinner pi-spin' : 'pi pi-user-plus'}
            disabled={isLoading}
            className="mt-3 w-full"
          />

          <div className="text-center mt-3">
            <span>Ja tem conta? </span>
            <Link to="/login" className="text-primary">
              Fazer login
            </Link>
          </div>
        </form>
        </Card>
      </div>
    </div>
  );
}

export default Register;
