import { api } from './client';
import type {
  AcceptInviteRequest,
  ChangePasswordRequest,
  EnableTwoFactorRequest,
  EnableTwoFactorResponse,
  ForgotPasswordRequest,
  InviteInfoDto,
  LoginRecoveryRequest,
  LoginRequest,
  LoginResponse,
  LoginTwoFactorRequest,
  MeDto,
  PasskeyCreationOptionsJson,
  PasskeyDto,
  PasskeyLoginRequest,
  PasskeyRegisterRequest,
  PasskeyRequestOptionsJson,
  RememberedDeviceDto,
  ResetPasswordWithTokenRequest,
  StatusOkResponse,
  TwoFactorSetupDto,
} from './types';

/** Cache do "este aparelho esta dispensado do codigo?" (aba Mais do app e menu do usuario no console). */
export const REMEMBERED_DEVICE_KEY = ['auth', '2fa-device'] as const;

export const authApi = {
  login: (body: LoginRequest) => api.post<LoginResponse>('/api/auth/login', body),
  loginTwoFactor: (body: LoginTwoFactorRequest) => api.post<StatusOkResponse>('/api/auth/login/2fa', body),
  loginRecovery: (body: LoginRecoveryRequest) => api.post<StatusOkResponse>('/api/auth/login/recovery', body),
  rememberedDevice: () => api.get<RememberedDeviceDto>('/api/auth/2fa/device'),
  forgetDevice: () => api.delete('/api/auth/2fa/device'),
  passkeys: () => api.get<PasskeyDto[]>('/api/auth/passkeys'),
  passkeyRegisterOptions: () => api.post<PasskeyCreationOptionsJson>('/api/auth/passkeys/register/options'),
  passkeyRegister: (body: PasskeyRegisterRequest) => api.post<PasskeyDto>('/api/auth/passkeys/register', body),
  deletePasskey: (id: string) => api.delete(`/api/auth/passkeys/${encodeURIComponent(id)}`),
  passkeyLoginOptions: () => api.post<PasskeyRequestOptionsJson>('/api/auth/passkeys/login/options'),
  passkeyLogin: (body: PasskeyLoginRequest) => api.post<LoginResponse>('/api/auth/passkeys/login', body),
  getTwoFactorSetup: () => api.get<TwoFactorSetupDto>('/api/auth/2fa/setup'),
  enableTwoFactor: (body: EnableTwoFactorRequest) => api.post<EnableTwoFactorResponse>('/api/auth/2fa/enable', body),
  logout: () => api.post<undefined>('/api/auth/logout'),
  me: () => api.get<MeDto>('/api/auth/me'),
  changePassword: (body: ChangePasswordRequest) => api.post<undefined>('/api/auth/password', body),
  forgotPassword: (body: ForgotPasswordRequest) => api.post<undefined>('/api/auth/password/forgot', body),
  resetPasswordWithToken: (body: ResetPasswordWithTokenRequest) =>
    api.post<undefined>('/api/auth/password/reset', body, { silent: true }),
  inviteInfo: (uid: string, token: string) => api.get<InviteInfoDto>('/api/auth/invite', { uid, token }, { silent: true }),
  acceptInvite: (body: AcceptInviteRequest) => api.post<undefined>('/api/auth/invite/accept', body, { silent: true }),
};
