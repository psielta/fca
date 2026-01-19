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
import { loginRequest, selectAuthStatus, selectAuthError, selectIsAuthenticated } from './authSlice';
import { loginSchema, type LoginFormData } from './auth.schemas';

export function Login() {
  const dispatch = useAppDispatch();
  const navigate = useNavigate();
  const status = useAppSelector(selectAuthStatus);
  const error = useAppSelector(selectAuthError);
  const isAuthenticated = useAppSelector(selectIsAuthenticated);

  const {
    control,
    handleSubmit,
    formState: { errors },
  } = useForm<LoginFormData>({
    resolver: zodResolver(loginSchema),
    defaultValues: {
      email: '',
      password: '',
    },
  });

  useEffect(() => {
    if (isAuthenticated) {
      navigate('/');
    }
  }, [isAuthenticated, navigate]);

  const onSubmit = (data: LoginFormData) => {
    dispatch(loginRequest(data));
  };

  const isLoading = status === 'loading';

  return (
    <div className="flex align-items-center justify-content-center min-h-screen surface-ground p-3">
      <div className="flex flex-column align-items-center w-full" style={{ maxWidth: '400px' }}>
        <div className="flex align-items-center gap-3 mb-4">
          <img src="/logo.svg" alt="FCA Logo" style={{ height: '48px', width: 'auto' }} />
          <span className="text-4xl font-bold text-primary">FCA</span>
        </div>
        <Card title="Login" className="w-full" style={{ maxWidth: '400px' }}>
        <form onSubmit={handleSubmit(onSubmit)} className="flex flex-column gap-3">
          {error && <Message severity="error" text={error} className="w-full" />}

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
                  feedback={false}
                  className={`w-full ${errors.password ? 'p-invalid' : ''}`}
                  disabled={isLoading}
                  inputClassName="w-full"
                  pt={{ root: { className: 'w-full' } }}
                />
              )}
            />
            {errors.password && (
              <small className="p-error">{errors.password.message}</small>
            )}
          </div>

          <Button
            type="submit"
            label={isLoading ? 'Entrando...' : 'Entrar'}
            icon={isLoading ? 'pi pi-spinner pi-spin' : 'pi pi-sign-in'}
            disabled={isLoading}
            className="mt-3 w-full"
          />

          <div className="text-center mt-3">
            <span>Ainda nao tem conta? </span>
            <Link to="/register" className="text-primary">
              Criar conta
            </Link>
          </div>
        </form>
        </Card>
      </div>
    </div>
  );
}

export default Login;
