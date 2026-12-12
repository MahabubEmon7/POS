import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';

export interface RoleLookupDto {
  id: string;
  name: string;
  description?: string | null;
}

export interface BranchLookupDto {
  id: string;
  name: string;
  code: string;
}

export interface UserLookupsDto {
  roles: RoleLookupDto[];
  branches: BranchLookupDto[];
}

export interface UserDto {
  id: string;
  fullName: string;
  username: string;
  email: string;
  roleId: string;
  roleName: string;
  branchId: string;
  branchName: string;
  isActive: boolean;
  createdAtUtc: string;
}

export interface CreateUserRequest {
  fullName: string;
  username: string;
  email: string;
  password: string;
  pin?: string | null;
  roleId: string;
  branchId: string;
  isActive: boolean;
}

export interface UpdateUserRequest {
  fullName: string;
  email: string;
  roleId: string;
  branchId: string;
  isActive: boolean;
  newPassword?: string | null;
  newPin?: string | null;
}

@Injectable({ providedIn: 'root' })
export class UsersService {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiUrl}/users`;

  getUsers(): Observable<UserDto[]> {
    return this.http.get<UserDto[]>(this.base);
  }

  getLookups(): Observable<UserLookupsDto> {
    return this.http.get<UserLookupsDto>(`${this.base}/lookups`);
  }

  createUser(payload: CreateUserRequest): Observable<UserDto> {
    return this.http.post<UserDto>(this.base, payload);
  }

  updateUser(id: string, payload: UpdateUserRequest): Observable<UserDto> {
    return this.http.put<UserDto>(`${this.base}/${id}`, payload);
  }

  deleteUser(id: string): Observable<void> {
    return this.http.delete<void>(`${this.base}/${id}`);
  }
}
