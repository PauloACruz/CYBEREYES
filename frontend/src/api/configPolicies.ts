import { api } from './client';
import type {
  ConfigCompliance,
  ConfigFileDto,
  ConfigMachine,
  ConfigPolicyDetail,
  ConfigPolicyOptions,
  ConfigPolicySummary,
  SaveConfigPolicyRequest,
} from './types';

const base = '/api/config-policies';

export const configPoliciesApi = {
  list: (clientId?: number | null) => api.get<ConfigPolicySummary[]>(base, clientId ? { clientId } : undefined),
  get: (id: number) => api.get<ConfigPolicyDetail>(`${base}/${id}`),
  /** Sem cliente: maquinas de todos os clientes (politica global; 403 para quem nao ve todos). */
  options: (clientId: number | null, silent = false) =>
    api.get<ConfigPolicyOptions>(`${base}/options`, clientId ? { clientId } : undefined, { silent }),
  machines: (id: number) => api.get<ConfigMachine[]>(`${base}/${id}/machines`),
  create: (body: SaveConfigPolicyRequest) => api.post<ConfigPolicyDetail>(base, body),
  update: (id: number, body: SaveConfigPolicyRequest) => api.put<ConfigPolicyDetail>(`${base}/${id}`, body),
  remove: (id: number) => api.delete(`${base}/${id}`),
  applyNow: (id: number) => api.post<{ machines: number }>(`${base}/${id}/apply`),
  clone: (id: number, body: { clientId: number | null; name: string }) => api.post<ConfigPolicyDetail>(`${base}/${id}/clone`, body),
  compliance: (clientId: number | null) => api.get<ConfigCompliance>(`${base}/compliance`, clientId ? { clientId } : undefined),
  /** Link comum: o cookie de sessão vai junto (download do CSV). */
  complianceCsvUrl: (clientId: number | null) => `${base}/compliance.csv${clientId ? `?clientId=${clientId}` : ''}`,
  upload: (clientId: number | null, file: File) => {
    const form = new FormData();
    if (clientId !== null) form.append('clientId', String(clientId));
    form.append('file', file);
    return api.post<ConfigFileDto>(`${base}/files`, form);
  },
  /** Link comum: o cookie de sessão vai junto (pré-visualização da imagem). */
  fileUrl: (fileId: number) => `${base}/files/${fileId}`,
  agent: (agentId: number) => api.get<ConfigMachine>(`/api/agents/${agentId}/config-policies`),
  applyAgent: (agentId: number) => api.post(`/api/agents/${agentId}/config-policies/apply`),
};
