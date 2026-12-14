import { z } from 'zod';
import { GrpcWebFetchTransport } from '@protobuf-ts/grpcweb-transport';
import { RpcError } from '@protobuf-ts/runtime-rpc';
import { AppointmentsGrpcClient } from '../grpc/appointments.client';
import type { RebookAppointmentRequest, RebookAppointmentResponse } from '../grpc/appointments';
import type { Appointment } from '../types/appointment';
import { useAuthStore } from '../store/useAuth';
import { useUserStore } from '../store/useUser';

const GRPC_BASE_URL =
  import.meta.env.VITE_API_GATEWAY_URL || 'http://localhost:7174';

const transport = new GrpcWebFetchTransport({
  baseUrl: GRPC_BASE_URL,
  format: 'binary',
  fetchInit: {
    credentials: 'include',
  },
});

const grpcClient = new AppointmentsGrpcClient(transport);

const rebookInputSchema = z.object({
  oldAppointmentId: z.string().uuid('Invalid appointment ID'),
  newAppointment: z.object({
    doctorId: z.string().uuid('Invalid doctor ID'),
    doctorName: z.string().trim().min(1, 'Doctor name is required'),
    doctorSpecialty: z.string().optional(),
    room: z.coerce.number().int().nonnegative().optional(),
    date: z.string().regex(/^\d{4}-\d{2}-\d{2}$/, 'Date must be YYYY-MM-DD'),
    time: z.string().trim().min(1, 'Time is required'),
    patientId: z.string().uuid('Invalid patient ID'),
    patientName: z.string().trim().min(1, 'Patient name is required'),
  }),
});

export const rebookAppointmentGrpc = async (oldAppointmentId: string, newAppointment: Omit<Appointment, 'id'>): Promise<RebookAppointmentResponse> => {
  const parsed = rebookInputSchema.safeParse({
    oldAppointmentId,
    newAppointment,
  });

  if (!parsed.success) {
    const message = parsed.error.issues.map((i) => i.message).join('; ');
    throw new Error(`Invalid rebook request: ${message}`);
  }

  const validData = parsed.data;

  const request: RebookAppointmentRequest = {
    oldAppointmentId: validData.oldAppointmentId,
    doctorId: validData.newAppointment.doctorId,
    doctorName: validData.newAppointment.doctorName,
    doctorSpecialty: validData.newAppointment.doctorSpecialty ?? '',
    room: Number(validData.newAppointment.room ?? 0),
    date: validData.newAppointment.date,
    time: validData.newAppointment.time,
    patientId: validData.newAppointment.patientId,
    patientName: validData.newAppointment.patientName,
  };

  try {
    const call = grpcClient.rebookAppointmentAsync(request);
    const { response } = await call;
    return response;
  } catch (error) {
    if (error instanceof RpcError && error.code === 'UNAUTHENTICATED') {
      useAuthStore.getState().setIsAuthenticated(false);
      useUserStore.getState().setUser(null);
    }
    throw error;
  }
};