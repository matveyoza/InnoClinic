export interface DoctorDto {
  id: string;
  userId?: string;
  firstName: string;
  lastName: string;
  userName: string;
  email: string;
  specialty: string;
  roomNumber: number;
  avatarUrl?: string | null;
  appointmentDuration: number;
}