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

export const rebookAppointmentGrpc = async (
  oldAppointmentId: string,
  newAppointment: Omit<Appointment, 'id'>
): Promise<RebookAppointmentResponse> => {
  const normalizedTime =
    newAppointment.time.length === 5
      ? `${newAppointment.time}:00`
      : newAppointment.time;

  const request: RebookAppointmentRequest = {
    oldAppointmentId,
    doctorId: newAppointment.doctorId,
    doctorName: newAppointment.doctorName,
    doctorSpecialty: newAppointment.doctorSpecialty ?? '',
    room: Number(newAppointment.room ?? 0),
    date: newAppointment.date,
    time: normalizedTime,
    patientId: newAppointment.patientId,
    patientName: newAppointment.patientName,
  };

  try {
    const call = grpcClient.rebookAppointment(request);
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