import {Component,inject,signal} from '@angular/core';
import {FormBuilder,ReactiveFormsModule,Validators as V} from '@angular/forms';
import {ActivatedRoute,Router,RouterLink} from '@angular/router';
import {AuthService,AuthState} from '../../core/services/auth';
import {RestaurantContext} from '../../core/services/restaurant';
import {safeReturn} from '../../core/guards/access';
import {CONFIG} from '../../core/config';
import {LucideStore} from '@lucide/angular';
import {AuthField,authFailure} from '../auth/auth-field';
@Component({imports:[ReactiveFormsModule,RouterLink,AuthField,LucideStore],styleUrl:'../auth/auth-page.scss',templateUrl:'./login.html'})
export class AdminLogin {
  readonly ctx=inject(RestaurantContext);readonly brand=inject(CONFIG).name;private auth=inject(AuthService);private session=inject(AuthState);private router=inject(Router);private route=inject(ActivatedRoute);
  readonly form=inject(FormBuilder).nonNullable.group({email:['',[V.required,V.email,V.maxLength(254)]],password:['',[V.required,V.maxLength(128)]]});readonly busy=signal(false);readonly message=signal('');constructor(){this.ctx.load();}
  async login(){this.form.markAllAsTouched();if(this.form.invalid||this.busy())return;this.busy.set(true);this.message.set('');try{const v=this.form.getRawValue();await this.auth.initialize();await this.auth.login(v.email,v.password);this.form.controls.password.reset();if(!this.session.canAccessAdmin()){this.message.set('This account does not have administration access.');return;}const url=safeReturn(this.route.snapshot.queryParamMap.get('returnUrl')||'');await this.router.navigateByUrl(url.startsWith('/admin/')&&url!=='/admin/login'?url:'/admin/dashboard',{replaceUrl:true});}catch(e){this.message.set(authFailure(e));}finally{this.busy.set(false);}}
}
