import {
  ChangeDetectionStrategy,
  Component,
  Input,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { Doctor } from '../../../core/models/doctor.model';
import { ApiUrlPipe } from '../../pipes/api-url.pipe';
import { RatingStarsComponent } from '../rating-stars/rating-stars.component';

@Component({
  selector: 'dc-doctor-card',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CommonModule, RouterModule, ApiUrlPipe, RatingStarsComponent],
  template: `
    <div class="card h-100 fade-in-up">
      <div class="card-body">
        <div class="d-flex gap-3">
          @if (doctor.profilePictureUrl | apiUrl) {
            <img [src]="doctor.profilePictureUrl | apiUrl" [alt]="doctor.fullName"
              class="rounded-circle" width="56" height="56"
              style="object-fit:cover" loading="lazy" />
          } @else {
            <div class="bg-primary bg-opacity-10 rounded-circle d-flex
              align-items-center justify-content-center flex-shrink-0"
              style="width:56px;height:56px">
              <i class="bi bi-person text-primary fs-4"></i>
            </div>
          }
          <div class="flex-grow-1 min-w-0">
            <h6 class="mb-0 fw-semibold">{{ doctor.fullName }}</h6>
            <small class="text-muted">{{ doctor.speciality }}</small>
            @if (doctor.city) {
              <div class="small text-muted mt-1">
                <i class="bi bi-geo-alt me-1"></i>{{ doctor.city }}
              </div>
            }
          </div>
        </div>

        <div class="d-flex align-items-center justify-content-between mt-3">
          <dc-rating-stars
            [rating]="doctor.averageRating"
            [count]="doctor.totalReviews"
            size="sm"
            [showLabel]="true"
            [showCount]="true" />
          @if (doctor.consultationFee) {
            <small class="fw-medium">{{ doctor.consultationFee | number:'1.3-3' }} TND</small>
          }
        </div>

        <a class="btn btn-outline-primary btn-sm w-100 mt-3"
          [routerLink]="['/doctors', doctor.id]">
          Voir le profil & Prendre RDV
        </a>
      </div>
    </div>
  `,
})
export class DoctorCardComponent {
  @Input({ required: true }) doctor!: Doctor;
}
